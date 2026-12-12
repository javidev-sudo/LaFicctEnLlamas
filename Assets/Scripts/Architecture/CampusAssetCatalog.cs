using System;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    public enum CampusAssetCategory
    {
        Furniture,
        LaboratoryEquipment,
        Auditorium,
        Bathroom,
        Vegetation,
        Structure,
        RoadFurniture,
        Vehicle,
        Other
    }

    public enum CampusAssetStatus
    {
        Candidate,
        Approved,
        Blocked,
        Retired
    }

    public enum CampusAnchorKind
    {
        Base,
        Hinge,
        Wheel,
        Surface,
        WallMount,
        CeilingMount,
        Root,
        Custom
    }

    public enum CampusPlacementMode
    {
        FloorProp,
        WallMounted,
        CeilingMounted,
        OnSurface,
        ParkedVehicle,
        Foliage,
        AssemblyPart
    }

    public enum CampusLodPolicy
    {
        NotApplicable,
        PreserveSource,
        RequireLodGroup
    }

    public enum CampusColliderPolicy
    {
        None,
        PreserveSource,
        Static,
        Convex,
        TriggerOnly
    }

    [Serializable]
    public sealed class CampusAssetDefinition
    {
        [SerializeField] private string assetId;
        [SerializeField] private GameObject prefab;
        [SerializeField] private CampusAssetCategory category;
        [SerializeField] private string styleId;

        [Header("Source and license")]
        [SerializeField] private string sourceUrl;
        [SerializeField] private string author;
        [SerializeField] private string sourceVersion;
        [SerializeField] private string sourceFormat;
        [SerializeField] private string sourceSha256;
        [SerializeField] private string licenseId;
        [SerializeField] private string licenseUrl;
        [SerializeField] private bool attributionRequired;
        [SerializeField, TextArea] private string attributionText;

        [Header("Dimensions and placement")]
        [SerializeField] private Vector3 nominalDimensionsMeters;
        [SerializeField] private Vector3 sourceForwardAxis = Vector3.forward;
        [SerializeField] private Bounds localBounds;
        [SerializeField] private Vector3 wrapperOffset;
        [SerializeField] private CampusAnchorKind anchor;
        [SerializeField] private Vector3 anchorOffset;
        [SerializeField] private CampusPlacementMode[] allowedPlacementModes = Array.Empty<CampusPlacementMode>();
        [SerializeField] private float[] allowedYawDegrees = { 0f };
        [SerializeField] private Vector2 allowedScaleRange = Vector2.one;
        [SerializeField] private string[] zoneIds = Array.Empty<string>();

        [Header("Visual and gameplay policy")]
        [SerializeField] private string materialProfileId;
        [SerializeField] private CampusLodPolicy lodPolicy;
        [SerializeField] private CampusColliderPolicy colliderPolicy;
        [SerializeField] private string gameplayAdapterTypeName;
        [SerializeField] private CampusAssetStatus status;

        public string AssetId => assetId;
        public GameObject Prefab => prefab;
        public CampusAssetCategory Category => category;
        public string StyleId => styleId;
        public string SourceUrl => sourceUrl;
        public string Author => author;
        public string SourceVersion => sourceVersion;
        public string SourceFormat => sourceFormat;
        public string SourceSha256 => sourceSha256;
        public string LicenseId => licenseId;
        public string LicenseUrl => licenseUrl;
        public bool AttributionRequired => attributionRequired;
        public string AttributionText => attributionText;
        public Vector3 NominalDimensionsMeters => nominalDimensionsMeters;
        public Vector3 SourceForwardAxis => sourceForwardAxis;
        public Bounds LocalBounds => localBounds;
        public Vector3 WrapperOffset => wrapperOffset;
        public CampusAnchorKind Anchor => anchor;
        public Vector3 AnchorOffset => anchorOffset;
        public CampusPlacementMode[] AllowedPlacementModes => Clone(allowedPlacementModes);
        public float[] AllowedYawDegrees => Clone(allowedYawDegrees);
        public Vector2 AllowedScaleRange => allowedScaleRange;
        public string[] ZoneIds => Clone(zoneIds);
        public string MaterialProfileId => materialProfileId;
        public CampusLodPolicy LodPolicy => lodPolicy;
        public CampusColliderPolicy ColliderPolicy => colliderPolicy;
        public string GameplayAdapterTypeName => gameplayAdapterTypeName;
        public CampusAssetStatus Status => status;

        public void ValidateForApproval()
        {
            string id = string.IsNullOrWhiteSpace(assetId) ? "<empty>" : assetId;
            if (status != CampusAssetStatus.Approved)
                throw new InvalidOperationException($"Campus asset '{id}' is not approved for placement.");
            if (prefab == null)
                throw new InvalidOperationException($"Campus asset '{id}' has no prefab reference.");
            if (!Enum.IsDefined(typeof(CampusAssetCategory), category))
                throw new InvalidOperationException($"Campus asset '{id}' has an invalid category.");
            if (string.IsNullOrWhiteSpace(styleId))
                throw new InvalidOperationException($"Campus asset '{id}' has no style ID.");

            ValidateHttpUrl(sourceUrl, id, "source URL");
            if (string.IsNullOrWhiteSpace(author))
                throw new InvalidOperationException($"Campus asset '{id}' has no source author.");
            if (string.IsNullOrWhiteSpace(sourceVersion) || string.IsNullOrWhiteSpace(sourceFormat))
                throw new InvalidOperationException($"Campus asset '{id}' is missing source version or format.");
            if (!IsSha256(sourceSha256))
                throw new InvalidOperationException($"Campus asset '{id}' has an invalid source hash; expected 64 hexadecimal characters.");
            if (string.IsNullOrWhiteSpace(licenseId))
                throw new InvalidOperationException($"Campus asset '{id}' has no verified license ID.");
            ValidateHttpUrl(licenseUrl, id, "license URL");
            if (attributionRequired && string.IsNullOrWhiteSpace(attributionText))
                throw new InvalidOperationException($"Campus asset '{id}' requires attribution text.");

            if (!IsFinitePositive(nominalDimensionsMeters.x) ||
                !IsFinitePositive(nominalDimensionsMeters.y) ||
                !IsFinitePositive(nominalDimensionsMeters.z))
                throw new InvalidOperationException($"Campus asset '{id}' must declare positive dimensions in meters.");
            if (!IsFinite(sourceForwardAxis.x) || !IsFinite(sourceForwardAxis.y) || !IsFinite(sourceForwardAxis.z) ||
                sourceForwardAxis.sqrMagnitude < 0.000001f)
                throw new InvalidOperationException($"Campus asset '{id}' has no valid source forward axis.");
            if (!IsFinitePositive(localBounds.size.x) || !IsFinitePositive(localBounds.size.y) || !IsFinitePositive(localBounds.size.z) ||
                !IsFinite(localBounds.center.x) || !IsFinite(localBounds.center.y) || !IsFinite(localBounds.center.z))
                throw new InvalidOperationException($"Campus asset '{id}' has invalid local bounds.");
            if (!Enum.IsDefined(typeof(CampusAnchorKind), anchor))
                throw new InvalidOperationException($"Campus asset '{id}' has an invalid semantic anchor.");
            if (allowedPlacementModes == null || allowedPlacementModes.Length == 0)
                throw new InvalidOperationException($"Campus asset '{id}' has no allowed placement modes.");
            ValidateUniqueEnumValues(allowedPlacementModes, id);
            if (allowedYawDegrees == null || allowedYawDegrees.Length == 0)
                throw new InvalidOperationException($"Campus asset '{id}' has no allowed rotations.");
            foreach (float yaw in allowedYawDegrees)
            {
                if (!IsFinite(yaw) || yaw < 0f || yaw > 360f)
                    throw new InvalidOperationException($"Campus asset '{id}' has an invalid allowed yaw rotation.");
            }
            if (!IsFinitePositive(allowedScaleRange.x) || !IsFinitePositive(allowedScaleRange.y) || allowedScaleRange.y < allowedScaleRange.x)
                throw new InvalidOperationException($"Campus asset '{id}' has an invalid allowed scale range.");
            ValidateZoneIds(zoneIds, id);
            if (string.IsNullOrWhiteSpace(materialProfileId))
                throw new InvalidOperationException($"Campus asset '{id}' has no material profile ID.");
            if (!Enum.IsDefined(typeof(CampusLodPolicy), lodPolicy))
                throw new InvalidOperationException($"Campus asset '{id}' has an invalid LOD policy.");
            if (!Enum.IsDefined(typeof(CampusColliderPolicy), colliderPolicy))
                throw new InvalidOperationException($"Campus asset '{id}' has an invalid collider policy.");
        }

        private static T[] Clone<T>(T[] values)
        {
            return values == null ? Array.Empty<T>() : (T[])values.Clone();
        }

        private static void ValidateHttpUrl(string value, string id, string field)
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new InvalidOperationException($"Campus asset '{id}' has an invalid {field}.");
        }

        private static bool IsSha256(string value)
        {
            if (value == null || value.Length != 64) return false;
            for (int i = 0; i < value.Length; i++)
            {
                if (!Uri.IsHexDigit(value[i])) return false;
            }
            return true;
        }

        private static void ValidateUniqueEnumValues<T>(T[] values, string id) where T : struct
        {
            var seen = new HashSet<T>();
            foreach (T value in values)
            {
                if (!Enum.IsDefined(typeof(T), value) || !seen.Add(value))
                    throw new InvalidOperationException($"Campus asset '{id}' has an invalid or duplicate placement mode.");
            }
        }

        private static void ValidateZoneIds(string[] values, string id)
        {
            if (values == null || values.Length == 0)
                throw new InvalidOperationException($"Campus asset '{id}' has no allowed zone IDs.");
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string value in values)
            {
                if (string.IsNullOrWhiteSpace(value) || !seen.Add(value.Trim()))
                    throw new InvalidOperationException($"Campus asset '{id}' has an empty or duplicate zone ID.");
            }
        }

        private static bool IsFinitePositive(float value)
        {
            return IsFinite(value) && value > 0f;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    [CreateAssetMenu(menuName = "FICCT/Campus/Campus Asset Catalog")]
    public sealed class CampusAssetCatalog : ScriptableObject
    {
        [SerializeField] private CampusAssetDefinition[] entries = Array.Empty<CampusAssetDefinition>();

        public int Count => entries == null ? 0 : entries.Length;

        public CampusAssetDefinition ResolveApproved(string assetId)
        {
            if (string.IsNullOrWhiteSpace(assetId))
                throw new ArgumentException("A campus asset ID is required.", nameof(assetId));

            ValidateCatalog();
            foreach (CampusAssetDefinition entry in entries)
            {
                if (!string.Equals(entry.AssetId, assetId, StringComparison.OrdinalIgnoreCase)) continue;
                if (entry.Status != CampusAssetStatus.Approved)
                    throw new InvalidOperationException($"Campus asset '{assetId}' is not approved for placement.");
                entry.ValidateForApproval();
                return entry;
            }

            throw new KeyNotFoundException($"Unknown campus asset ID '{assetId}'.");
        }

        public void ValidateCatalog()
        {
            if (entries == null)
                throw new InvalidOperationException("Campus asset catalog entries are missing.");

            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CampusAssetDefinition entry in entries)
            {
                if (entry == null)
                    throw new InvalidOperationException("Campus asset catalog contains an empty entry.");
                if (string.IsNullOrWhiteSpace(entry.AssetId) || entry.AssetId.Trim() != entry.AssetId || ContainsWhitespace(entry.AssetId))
                    throw new InvalidOperationException("Campus asset catalog entry has an invalid stable asset ID.");
                if (!ids.Add(entry.AssetId))
                    throw new InvalidOperationException($"Campus asset catalog contains duplicate asset ID '{entry.AssetId}'.");
                if (!Enum.IsDefined(typeof(CampusAssetStatus), entry.Status))
                    throw new InvalidOperationException($"Campus asset '{entry.AssetId}' has an invalid approval status.");
                if (entry.Status == CampusAssetStatus.Approved)
                    entry.ValidateForApproval();
            }
        }

        private static bool ContainsWhitespace(string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                if (char.IsWhiteSpace(value[i])) return true;
            }
            return false;
        }
    }
}
