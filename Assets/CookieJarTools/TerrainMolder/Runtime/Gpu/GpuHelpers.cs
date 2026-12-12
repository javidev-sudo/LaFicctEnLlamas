using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.Gpu
{
	/// <summary>
	/// Contains helper methods for passing data (masks, curves, texture rules, etc.) to compute shaders.
	/// </summary>
	internal static class GpuHelpers
	{
		/// <summary>
		/// Passes mask textures to the compute shader by creating a Texture2DArray and compute buffers
		/// for the mask widths and heights.
		/// </summary>
		/// <param name="computeShader">The compute shader to set data on.</param>
		/// <param name="textures">List of mask textures.</param>
		/// <param name="kernel">Kernel index to set parameters for.</param>
		/// <param name="widthBuffer">Output compute buffer for mask widths.</param>
		/// <param name="heightBuffer">Output compute buffer for mask heights.</param>
		/// <param name="maskTextureArray">Output texture array; the caller must destroy it after dispatching.</param>
		internal static void PassMaskTexturesToComputeShader(
			ComputeShader computeShader,
			List<Texture2D> textures,
			int kernel,
			out ComputeBuffer widthBuffer,
			out ComputeBuffer heightBuffer,
			out Texture2DArray maskTextureArray)
		{
			var masksCount = textures.Count;
			var maskHeight = masksCount > 0 ? textures[0].height : 1;
			var maskWidth = masksCount > 0 ? textures[0].width : 1;

			var depth = masksCount > 0 ? masksCount : 1;
			maskTextureArray = new Texture2DArray(maskWidth, maskHeight, depth, TextureFormat.RGBA32, false);

			var maskWidths = new int[depth];
			var maskHeights = new int[depth];

			for (var i = 0; i < depth; i++)
			{
				var mask = i < masksCount ? textures[i] : null;
				if (mask == null) continue;

				Graphics.CopyTexture(mask, 0, 0, maskTextureArray, i, 0);
				maskWidths[i] = mask.width;
				maskHeights[i] = mask.height;
			}

			computeShader.SetTexture(kernel, ShaderProperties.MaskTextures, maskTextureArray);

			widthBuffer = new ComputeBuffer(maskWidths.Length, sizeof(int));
			heightBuffer = new ComputeBuffer(maskHeights.Length, sizeof(int));
			widthBuffer.SetData(maskWidths);
			heightBuffer.SetData(maskHeights);

			computeShader.SetBuffer(kernel, ShaderProperties.Widths, widthBuffer);
			computeShader.SetBuffer(kernel, ShaderProperties.Heights, heightBuffer);
			computeShader.SetInt(ShaderProperties.MaskCount, masksCount);
		}

		/// <summary>
		/// Passes curve keyframe data to the compute shader by flattening the AnimationCurves.
		/// Each keyframe is stored as a Vector4 (time, value, inTangent, outTangent).
		/// Also passes the number of curves and keyframe counts per curve.
		/// </summary>
		/// <param name="computeShader">The compute shader to set data on.</param>
		/// <param name="curves">List of AnimationCurves.</param>
		/// <param name="kernel">Kernel index to set parameters for.</param>
		/// <param name="keyframeBuffer">Output compute buffer containing keyframe data.</param>
		internal static void PassCurvesToShader(
			ComputeShader computeShader,
			List<AnimationCurve> curves,
			int kernel,
			out ComputeBuffer keyframeBuffer)
		{
			var curveCount = curves.Count;
			var keyframeData = new List<Vector4>();
			var keyframeCounts = new int[curveCount];

			var fallbackKeyFrames = new[] { new Keyframe(0, 1), new Keyframe(1, 1) };

			for (var i = 0; i < curveCount; i++)
			{
				var curve = curves[i] ?? new AnimationCurve(fallbackKeyFrames);
				var curveKeys = curve.keys;
				if (curveKeys.Length <= 0)
					curveKeys = fallbackKeyFrames;

				keyframeCounts[i] = curveKeys.Length;

				foreach (var key in curveKeys)
					keyframeData.Add(new Vector4(key.time, key.value, key.inTangent, key.outTangent));
			}

			var keyframeArray = keyframeData.ToArray();
			keyframeBuffer = new ComputeBuffer(Mathf.Max(1, keyframeArray.Length), sizeof(float) * 4);
			keyframeBuffer.SetData(keyframeArray.Length > 0 ? keyframeArray : new Vector4[1]);

			computeShader.SetBuffer(kernel, ShaderProperties.Buffer, keyframeBuffer);
			computeShader.SetInt(ShaderProperties.Count, curveCount);
			computeShader.SetInts(ShaderProperties.Counts, keyframeCounts);
		}

		/// <summary>
		/// Passes texture rules to the compute shader by converting the list of TextureRule into a compute buffer.
		/// Each rule is converted into a TextureRuleData struct.
		/// </summary>
		/// <param name="computeShader">The compute shader to set data on.</param>
		/// <param name="textureRules">List of texture rules to pass.</param>
		/// <param name="terrainLayerMap">Terrain layer data (used to set total layer count).</param>
		/// <param name="kernel">Kernel index to set parameters for.</param>
		internal static ComputeBuffer PassTextureRulesToShader(
			ComputeShader computeShader,
			List<TextureRule> textureRules,
			TerrainLayerData terrainLayerMap,
			int kernel,
			out List<AnimationCurve> blendCurves
		)
		{
			var usedLayers = terrainLayerMap.GetUsedTerrainLayers();
			var terrainLayerCount = usedLayers.Length;

			var stride = Marshal.SizeOf<TextureRuleData>();
			var ruleArray = new TextureRuleData[textureRules.Count];
			var blendCurveList = new List<AnimationCurve>();
			var validRuleCount = 0;

			for (var i = 0; i < textureRules.Count; i++)
			{
				var rule = textureRules[i];

				if (rule.Channel < 0 || rule.Channel >= terrainLayerCount)
				{
					Debug.LogError($"Rule {i}: invalid channel index {rule.Channel}, skipping");
					continue;
				}

				var ruleData = new TextureRuleData
				{
					MinHeight = rule.MinHeight,
					MaxHeight = rule.MaxHeight,
					MinAngle = rule.MinAngle,
					MaxAngle = rule.MaxAngle,
					Channel = rule.Channel,
					UseBlendMask = rule.BlendMode == TextureBlendMode.UseTextureBlendMask ? 1 : 0,
					UseHeightMapMask = rule.BlendMode == TextureBlendMode.UseHeightMask ? 1 : 0,
					BlendCurveIndex = -1
				};

				if (rule.BlendMode == TextureBlendMode.UseTextureBlendMask)
				{
					ruleData.BlendCurveIndex = blendCurveList.Count;
					blendCurveList.Add(rule.TextureBlendMask);
				}

				ruleArray[validRuleCount++] = ruleData;
			}

			var ruleBuffer = new ComputeBuffer(Mathf.Max(1, validRuleCount), stride);
			ruleBuffer.SetData(ruleArray[..validRuleCount]);

			computeShader.SetBuffer(kernel, ShaderProperties.Rules, ruleBuffer);
			computeShader.SetInt(ShaderProperties.TextureRuleCount, validRuleCount);
			computeShader.SetInt(ShaderProperties.TotalLayersCount, usedLayers.Length);

			blendCurves = blendCurveList;

			return ruleBuffer;
		}
	}
}
