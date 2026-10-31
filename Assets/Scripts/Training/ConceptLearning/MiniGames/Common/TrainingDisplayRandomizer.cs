using System.Collections.Generic;
using UnityEngine;

public static class TrainingDisplayRandomizer
{
    public static List<T> ShuffledCopy<T>(IList<T> source)
    {
        List<T> result = new List<T>();
        if (source == null)
            return result;

        for (int i = 0; i < source.Count; i++)
            result.Add(source[i]);

        ShuffleInPlace(result);
        return result;
    }

    public static void ShuffleInPlace<T>(IList<T> items)
    {
        if (items == null)
            return;

        for (int i = items.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            T temp = items[i];
            items[i] = items[swapIndex];
            items[swapIndex] = temp;
        }
    }
}
