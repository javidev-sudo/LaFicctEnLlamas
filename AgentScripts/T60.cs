using UnityEngine;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FicctModulo236.Interaction;
public static class T60
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        var dm = DrillManager.Instance; var pl = dm.Player;
        var signs = Object.FindObjectsByType<EmergencySign>(FindObjectsInactive.Exclude);
        var el = Object.FindAnyObjectByType<EmergencyLighting>();
        await Task.Delay(500);
        pl.TeleportTo(new Vector3(0.1f, 15.0f, 20f)); pl.ViewController.Yaw = 0f; pl.ViewController.Pitch = -3f;
        await Task.Delay(800);
        sb.AppendLine($"antes: señales {string.Join(",", signs.GroupBy(s => s.State).Select(g => g.Key + "=" + g.Count()))}");
        dm.StartFire(); await Task.Delay(1500);
        System.IO.File.WriteAllText("C:/Users/LENOVO/AppData/Local/Temp/claude/s/226101683647/scratchpad/t60_phase.txt", "fire");
        dm.RaiseAlarm(true); await Task.Delay(1500);
        sb.AppendLine($"alarma: luces normales apagadas={el.NormalLightsOff} emergencia activa={el.Active}; señales {string.Join(",", signs.GroupBy(s => s.State).Select(g => g.Key + "=" + g.Count()))}");
        Object.FindAnyObjectByType<RouteBlocker>().ForceCollapse(); await Task.Delay(1500);
        sb.AppendLine($"derrumbe: señales {string.Join(",", signs.GroupBy(s => s.State).Select(g => g.Key + "=" + g.Count()))}");
        return sb.ToString();
    }
}
