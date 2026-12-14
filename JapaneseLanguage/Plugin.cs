using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace JapaneseLanguage;

[BepInPlugin("SeiyaDev.DWNO.JapaneseLanguage", "JapaneseLanguage", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    public override void Load()
    {
        // Set the game's cached language before it queries Steam for the first time.
        int previous = Language.m_systemLangage;
        Language.m_systemLangage = (int)SystemLanguage.Japanese;
        try
        {
            if (Language.IsJapanese && Language.systemLaungage == SystemLanguage.Japanese)
            {
                Log.LogInfo($"Japanese selected. Language file code: {Language.GetLanguageFileCode()}");
                return;
            }
            Log.LogWarning("Japanese selection failed. Restoring the original language.");
        }
        catch
        {
            Language.m_systemLangage = previous;
            throw;
        }
        Language.m_systemLangage = previous;
    }
}
