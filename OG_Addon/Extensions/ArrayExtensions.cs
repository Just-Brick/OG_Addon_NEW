using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace OG_Addon.Extensions
{
    public static class Il2CppStructArrayExtensions
    {
        /// <summary>
        /// Adds element at the end of  Il2CppStringArray
        /// </summary>
        public static Il2CppStringArray Add(this Il2CppStringArray array, string newItem)
        {
            if (array == null)
            {
                var newArray0 = new Il2CppStringArray(1);
                newArray0[0] = newItem;
                return newArray0;
            }

            var newArray = new Il2CppStringArray(array.Length + 1);
            for (int i = 0; i < array.Length; i++)
            {
                newArray[i] = array[i];
            }
            newArray[array.Length] = newItem;
            return newArray;
        }
    }
}
