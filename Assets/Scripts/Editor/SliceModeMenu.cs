// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: ver prototypes/kezor-vertical-slice/PLAN.md
// Date: 2026-11-30
using UnityEditor;
using UnityEngine;

namespace Kezor.EditorTools
{
    /// <summary>Menu "Kezor/Modo fatia": liga o modo da Vertical Slice no servidor deste PC (runa x5, herói nível 15 com arma +6).</summary>
    public static class SliceModeMenu
    {
        private const string Path = "Kezor/Modo fatia (Vertical Slice)";
        private const string Key = "kezor.slice";

        [MenuItem(Path)]
        private static void Toggle()
        {
            bool on = PlayerPrefs.GetInt(Key, 0) != 1;
            PlayerPrefs.SetInt(Key, on ? 1 : 0);
            PlayerPrefs.Save();
            Debug.Log($"[Kezor] modo fatia {(on ? "LIGADO" : "desligado")}. Vale para o próximo Play (servidor deste PC).");
        }

        [MenuItem(Path, true)]
        private static bool Validate()
        {
            Menu.SetChecked(Path, PlayerPrefs.GetInt(Key, 0) == 1);
            return true;
        }
    }
}
