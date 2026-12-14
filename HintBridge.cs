using System;
using System.Collections.Generic;
using System.Reflection;
using LabApi.Features.Wrappers;
using LabLogger = LabApi.Features.Console.Logger;

namespace SpectatorList
{
    internal sealed class HintBridge
    {
        private const string HintId = "SpectatorList.Hud";

        private bool _resolved;
        private bool _hsmAvailable;
        private MethodInfo _pdGetMethod;
        private MethodInfo _pdAddHintMethod;
        private MethodInfo _pdGetHintMethod;
        private MethodInfo _pdRemoveHintMethod;
        private Type _hintType;
        private PropertyInfo _propId;
        private PropertyInfo _propText;
        private PropertyInfo _propFontSize;
        private PropertyInfo _propYCoord;
        private PropertyInfo _propAlignment;
        private PropertyInfo _propHide;
        private object _rightAlignValue;

        private readonly Dictionary<int, string> _lastNativeText = new Dictionary<int, string>();
        private readonly HashSet<int> _hsmActive = new HashSet<int>();

        public bool IsHintServiceMeowActive
        {
            get
            {
                EnsureResolved();
                return _hsmAvailable;
            }
        }

        public void ResetProbe()
        {
            if (!_hsmAvailable)
                _resolved = false;
        }

        private void EnsureResolved()
        {
            if (_resolved)
                return;
            _resolved = true;

            try
            {
                Assembly hsmAsm = null;
                Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < loaded.Length; i++)
                {
                    Assembly asm = loaded[i];
                    string name = asm.GetName().Name;
                    if (name != null && name.IndexOf("HintServiceMeow", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (asm.GetType("HintServiceMeow.Core.Utilities.PlayerDisplay", false) != null)
                        {
                            hsmAsm = asm;
                            break;
                        }
                    }
                }

                if (hsmAsm == null)
                    return;

                Type pdType = hsmAsm.GetType("HintServiceMeow.Core.Utilities.PlayerDisplay", false);
                Type hintType = hsmAsm.GetType("HintServiceMeow.Core.Models.Hints.Hint", false);
                Type abstractHintType = hsmAsm.GetType("HintServiceMeow.Core.Models.Hints.AbstractHint", false);
                Type alignType = hsmAsm.GetType("HintServiceMeow.Core.Enum.HintAlignment", false);
                if (pdType == null || hintType == null || abstractHintType == null || alignType == null)
                    return;

                MethodInfo getMethod = pdType.GetMethod(
                    "Get",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new Type[] { typeof(ReferenceHub) },
                    null);
                MethodInfo addMethod = pdType.GetMethod(
                    "AddHint",
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new Type[] { abstractHintType },
                    null);
                MethodInfo getHintMethod = pdType.GetMethod(
                    "GetHint",
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new Type[] { typeof(string) },
                    null);
                MethodInfo removeHintMethod = pdType.GetMethod(
                    "RemoveHint",
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new Type[] { typeof(string) },
                    null);

                if (getMethod == null || addMethod == null || getHintMethod == null)
                    return;

                PropertyInfo pId = hintType.GetProperty("Id");
                PropertyInfo pText = hintType.GetProperty("Text");
                PropertyInfo pFont = hintType.GetProperty("FontSize");
                PropertyInfo pY = hintType.GetProperty("YCoordinate");
                PropertyInfo pAlign = hintType.GetProperty("Alignment");
                PropertyInfo pHide = hintType.GetProperty("Hide");
                if (pId == null || pText == null || pHide == null)
                    return;

                _pdGetMethod = getMethod;
                _pdAddHintMethod = addMethod;
                _pdGetHintMethod = getHintMethod;
                _pdRemoveHintMethod = removeHintMethod;
                _hintType = hintType;
                _propId = pId;
                _propText = pText;
                _propFontSize = pFont;
                _propYCoord = pY;
                _propAlignment = pAlign;
                _propHide = pHide;
                _rightAlignValue = Enum.Parse(alignType, "Right");
                _hsmAvailable = true;
            }
            catch (Exception ex)
            {
                _hsmAvailable = false;
                LabLogger.Warn("[SpectatorList] HintServiceMeow bridge unavailable, falling back to LabAPI hints: " + ex.Message);
            }
        }

        public void ShowOrUpdate(Player player, string text, float fallbackDuration, Config cfg)
        {
            if (player == null || player.IsDestroyed || !player.IsReady)
                return;

            int pid = player.PlayerId;
            if (cfg != null && cfg.UseHintServiceMeow)
            {
                EnsureResolved();
                if (_hsmAvailable && TryUpdateHsm(player, text, cfg))
                {
                    _lastNativeText.Remove(pid);
                    return;
                }
            }

            int fontSize = cfg != null && cfg.FontSize > 0 ? cfg.FontSize : 20;
            string formatted = string.Format("<align=right><size={0}>{1}</size></align>", fontSize, text);
            _lastNativeText[pid] = formatted;
            player.SendHint(formatted, fallbackDuration);
        }

        public void Clear(Player player)
        {
            if (player == null || player.IsDestroyed)
                return;

            int pid = player.PlayerId;
            if (_hsmActive.Remove(pid) && _hsmAvailable)
            {
                TryClearHsm(player);
            }

            if (_lastNativeText.Remove(pid) && player.IsReady)
            {
                player.SendHint(string.Empty, 0.1f);
            }
        }

        public void ClearTracked(int playerId)
        {
            _lastNativeText.Remove(playerId);
            _hsmActive.Remove(playerId);
        }

        public void ResetAll()
        {
            _lastNativeText.Clear();
            _hsmActive.Clear();
        }

        private bool TryUpdateHsm(Player player, string text, Config cfg)
        {
            try
            {
                ReferenceHub hub = player.ReferenceHub;
                if (hub == null)
                    return false;

                object display = _pdGetMethod.Invoke(null, new object[] { hub });
                if (display == null)
                    return false;

                object hint = _pdGetHintMethod.Invoke(display, new object[] { HintId });
                bool isNew = false;
                if (hint == null)
                {
                    hint = Activator.CreateInstance(_hintType);
                    _propId.SetValue(hint, HintId, null);
                    if (_propAlignment != null && _rightAlignValue != null)
                        _propAlignment.SetValue(hint, _rightAlignValue, null);
                    isNew = true;
                }

                string existingText = _propText.GetValue(hint, null) as string;
                bool existingHide = (bool)_propHide.GetValue(hint, null);
                int fontSize = cfg != null && cfg.FontSize > 0 ? cfg.FontSize : 20;
                float yCoord = cfg != null ? cfg.YCoordinate : 140f;
                int existingFontSize = _propFontSize != null ? (int)_propFontSize.GetValue(hint, null) : fontSize;
                float existingYCoord = _propYCoord != null ? (float)_propYCoord.GetValue(hint, null) : yCoord;

                if (!isNew && existingText == text && !existingHide && existingFontSize == fontSize && Math.Abs(existingYCoord - yCoord) < 0.01f)
                {
                    _hsmActive.Add(player.PlayerId);
                    return true;
                }

                if (_propFontSize != null)
                    _propFontSize.SetValue(hint, fontSize, null);
                if (_propYCoord != null)
                    _propYCoord.SetValue(hint, yCoord, null);
                _propText.SetValue(hint, text, null);
                _propHide.SetValue(hint, false, null);

                if (isNew)
                    _pdAddHintMethod.Invoke(display, new object[] { hint });

                _hsmActive.Add(player.PlayerId);
                return true;
            }
            catch (Exception ex)
            {
                if (cfg != null && cfg.Debug)
                    LabLogger.Debug("[SpectatorList] HSM update failed, falling back to SendHint: " + ex.Message, true);
                return false;
            }
        }

        private void TryClearHsm(Player player)
        {
            try
            {
                ReferenceHub hub = player.ReferenceHub;
                if (hub == null)
                    return;

                object display = _pdGetMethod.Invoke(null, new object[] { hub });
                if (display == null)
                    return;

                if (_pdRemoveHintMethod != null)
                {
                    _pdRemoveHintMethod.Invoke(display, new object[] { HintId });
                }
                else
                {
                    object hint = _pdGetHintMethod.Invoke(display, new object[] { HintId });
                    if (hint != null)
                        _propHide.SetValue(hint, true, null);
                }
            }
            catch
            {
                // Best effort clear on role change or disconnect.
            }
        }
    }
}
