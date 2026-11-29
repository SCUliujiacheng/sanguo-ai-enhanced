using UnityEngine;

// A faction keeps its opening banner when another officer succeeds its ruler.
public static class FactionFlagRules
{
    public static int GetPreferredFlag(string name)
    {
        if (string.IsNullOrEmpty(name)) return 0;
        string[] originals = ZhongWen.Instance.kingNames;
        for (int i = 0; i < originals.Length; i++)
            if (name == originals[i] && i != 18) return i + 1;
        switch (name)
        {
            case "马超": return 11; // Ma Teng's Ma banner
            case "曹丕": case "曹睿": case "曹叡": return 1; // Cao Cao's Wei banner
            case "刘禅": return 2; // Liu Bei's Shu banner
            case "孙策": return 3;
            case "公孙康": return 7;
            default: return 0;
        }
    }

    public static int GetFlagIndex(int kingIndex)
    {
        if (kingIndex == Informations.Instance.kingNum) return 19;
        int general = ScenarioCatalog.GetOpeningRuler(Controller.MODSelect, kingIndex);
        if (general < 0) return 0;
        int legacy = GetPreferredFlag(ZhongWen.Instance.GetGeneralName(general));
        return legacy > 0 ? legacy : 31 + general;
    }

    public static string GetAnimationName(int kingIndex)
    {
        return AnimationName(GetFlagIndex(kingIndex));
    }

    private static string AnimationName(int flag)
    {
        if (flag == 0) return string.Empty;
        return flag <= 30 ? "Flag" + flag : "RulerFlag" + (flag - 31);
    }

    public static void Apply(exSpriteAnimation animation, int kingIndex)
    {
        if (animation == null) return;
        int flag = GetFlagIndex(kingIndex);
        string name = AnimationName(flag);
        Renderer renderer = animation.GetComponent<Renderer>();
        if (name.Length == 0) { renderer.enabled = false; return; }
        if (flag > 30)
            FactionFlagArt.EnsureAnimation(animation, flag - 31);
        animation.Play(name);
        renderer.enabled = true;
    }
}
