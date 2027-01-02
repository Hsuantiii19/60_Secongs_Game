using UnityEngine;

namespace CatchUp
{
    internal static class EndingGalleryStorage
    {
        private const string Prefix = "CatchUp.Ending.";
        internal static bool Has(string id) => PlayerPrefs.GetInt(Prefix + id, 0) == 1;

        internal static bool Unlock(string id)
        {
            if (Has(id))
                return false;
            PlayerPrefs.SetInt(Prefix + id, 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
