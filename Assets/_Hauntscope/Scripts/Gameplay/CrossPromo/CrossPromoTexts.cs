using System;
using UnityEngine;

namespace Hauntscope.Gameplay.CrossPromo
{
    // The card's line per language in the crosspromo value. Field names are the JSON keys JsonUtility binds to, and a
    // regional language shares its base key: es-419 reads "es", pt-BR reads "pt".
    [Serializable]
    public sealed class CrossPromoTexts
    {
        [SerializeField] private string en;
        [SerializeField] private string uk;
        [SerializeField] private string es;
        [SerializeField] private string pt;
        [SerializeField] private string de;
        [SerializeField] private string id;

        // Empty when the value has no line for this language.
        public string For(string language)
        {
            var separator = language.IndexOf('-');
            switch (separator > 0 ? language.Substring(0, separator) : language)
            {
                case "en":
                    return en;
                case "uk":
                    return uk;
                case "es":
                    return es;
                case "pt":
                    return pt;
                case "de":
                    return de;
                case "id":
                    return id;
                default:
                    return string.Empty;
            }
        }
    }
}
