// One-off diagnostic: list the PassType enum values in this Unity version.
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class ListPassTypes
{
    public static void List()
    {
        foreach (string name in Enum.GetNames(typeof(PassType)))
            Debug.Log("[PassType] " + name + " = " + (int)Enum.Parse(typeof(PassType), name));
    }
}
