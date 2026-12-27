using GeceVolt;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// Signed volume of every closed primitive: positive means the faces look outwards.
public static class MeshCheck
{
    public static void Run()
    {
        var tests = new Dictionary<string, Action<MeshKit>>
        {
            { "box", k => k.Box(Vector3.one, Vector3.one) }, { "taper", k => k.Taper(Vector3.zero, Vector3.one, 0.5f, 0.7f) },
            { "cyl up", k => k.Cyl(Vector3.zero, Vector3.up, 1, 0.5f) }, { "cyl down", k => k.Cyl(Vector3.up, Vector3.zero, 1, 0.5f) }, { "cyl z", k => k.Cyl(Vector3.zero, Vector3.forward, 1, 0) }, { "cyl x", k => k.Cyl(Vector3.zero, Vector3.right, 1, 1) }, { "cyl -x", k => k.Cyl(Vector3.zero, Vector3.left, 1, 1) },
            { "loft down", k => k.Loft(new[] { new Vector4(1, 1, 1), new Vector4(1, 1, -1) }) }, { "loft up", k => k.Loft(new[] { new Vector4(1, 1, -1), new Vector4(1, 1, 1) }) },
            { "sphere", k => k.Sphere(Vector3.zero, Vector3.one) }, { "ring", k => k.Ring(Vector3.zero, 2, 0.3f) }, { "wing", k => k.Wing(0.5f, 1, -1, 0, 3, 0, -1, 0, 0.3f, 0.1f) }, { "rock", k => k.Rock(Vector3.zero, Vector3.one, 3) },
            { "prism ccw", k => k.Prism(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, 0, 1) }, { "prism cw", k => k.Prism(new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }, 0, 1) },
        };
        int bad = 0;
        foreach (var t in tests) for (int m = 0; m < 2; m++)
            {
                var k = new MeshKit(); if (m == 1) k.Push(Vector3.zero, Quaternion.identity, new Vector3(-1, 1, 1)); t.Value(k); float v = 0; int n = 0; for (int i = 0; i < k.T.Count; i += 3) { Vector3 a = k.V[k.T[i]], b = k.V[k.T[i + 1]], c = k.V[k.T[i + 2]]; v += Vector3.Dot(a, Vector3.Cross(b, c)) / 6; if (Vector3.Dot(Vector3.Cross(b - a, c - a), k.N[k.T[i]]) < 0) n++; }
                bool ok = v > 0 && n == 0; if (!ok) bad++; Debug.Log("MESH " + t.Key + (m == 1 ? " mirrored" : "") + " volume " + v.ToString("0.000") + " flipped normals " + n + (ok ? "" : "  <<< BAD"));
            }
        Debug.Log("MESH bad " + bad); if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
