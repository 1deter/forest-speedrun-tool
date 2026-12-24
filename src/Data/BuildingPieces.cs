using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// One drawn piece of a building (a log): its mesh, and its place in the
    /// building's own frame (the recorded place and rotation).
    public struct BuildingPiece
    {
        public int Mesh;         // index into BuildingPieces.Meshes
        public Vector3 P, Euler, Scale;
    }

    // ------------------------------------------------------------------
    // What a wall, floor, fence or stairs is made of (T-0972). The game lays
    // those out piece by piece from the points the player set, with random
    // log rotations, so there is no model to copy: a run keeps the pieces
    // themselves, by the name of the game's mesh (Game/BuildWatch reads them,
    // Game/ReplayBuildings draws them).
    //
    // In the run file, after the building's `b|` line, one line per mesh:
    //   bp|<mesh>|x,y,z,rx,ry,rz[,s | ,sx,sy,sz]|...
    // centimetres and tenths of a degree, the scale left out at 1: about 30
    // bytes a log. Older versions skip the line. Tested: BuildingPiecesTests.
    // ------------------------------------------------------------------
    public sealed class BuildingPieces
    {
        /// Per building; one with more keeps its box.
        public const int Max = 300;

        public const string LineStart = "bp|";

        public readonly List<string> Meshes = new List<string>();
        public readonly List<BuildingPiece> Items = new List<BuildingPiece>();

        /// Round all of its logs, in the building's own frame, once Game/BuildWatch has read them (T-2327): the building's
        /// box then (RunBuilding.Fit). It stays when the logs go (Clear); a file keeps it in the building's line.
        public BuildingBox Box;

        public void Clear() { Meshes.Clear(); Items.Clear(); }

        /// `other`'s pieces in place of its own (a run holds on to this object).
        public void Take(BuildingPieces other)
        {
            if (ReferenceEquals(other, this)) return;
            Clear();
            Meshes.AddRange(other.Meshes);
            Items.AddRange(other.Items);
        }

        /// False when it is full or the mesh has no name.
        public bool Add(string mesh, Vector3 p, Vector3 euler, Vector3 scale)
        {
            if (string.IsNullOrEmpty(mesh) || Items.Count >= Max) return false;
            BuildingPiece piece;
            piece.Mesh = Meshes.IndexOf(mesh);
            if (piece.Mesh < 0) { piece.Mesh = Meshes.Count; Meshes.Add(mesh); }
            piece.P = p; piece.Euler = euler; piece.Scale = scale;
            Items.Add(piece);
            return true;
        }

        /// The `bp|` lines (each ends with `newLine`); `clean` makes a name safe for a field.
        public void Write(StringBuilder sb, string newLine, Func<string, string> clean)
        {
            for (int m = 0; m < Meshes.Count; m++)
            {
                sb.Append(LineStart).Append(clean(Meshes[m]));
                for (int i = 0; i < Items.Count; i++)
                {
                    BuildingPiece p = Items[i];
                    if (p.Mesh != m) continue;
                    sb.Append('|').Append(N(p.P.x, "0.##")).Append(',').Append(N(p.P.y, "0.##")).Append(',').Append(N(p.P.z, "0.##"))
                      .Append(',').Append(N(p.Euler.x, "0.#")).Append(',').Append(N(p.Euler.y, "0.#")).Append(',').Append(N(p.Euler.z, "0.#"));
                    Vector3 s = p.Scale;
                    if (Same(s.x, s.y) && Same(s.x, s.z))
                    {
                        if (!Same(s.x, 1f)) sb.Append(',').Append(N(s.x, "0.###"));
                    }
                    else sb.Append(',').Append(N(s.x, "0.###")).Append(',').Append(N(s.y, "0.###")).Append(',').Append(N(s.z, "0.###"));
                }
                sb.Append(newLine);
            }
        }

        /// One `bp|` line split at '|'. A field that is not a piece is left out.
        public void Read(string[] parts)
        {
            if (parts.Length < 3) return;
            for (int i = 2; i < parts.Length; i++)
            {
                string[] f = parts[i].Split(',');
                if (f.Length != 6 && f.Length != 7 && f.Length != 9) continue;
                float[] v = new float[f.Length];
                bool ok = true;
                for (int k = 0; k < f.Length; k++)
                    if (!float.TryParse(f[k], NumberStyles.Float, CultureInfo.InvariantCulture, out v[k]) || float.IsNaN(v[k]) || float.IsInfinity(v[k])) ok = false;
                if (!ok) continue;
                float one = f.Length == 7 ? v[6] : 1f;
                Vector3 s = f.Length == 9 ? new Vector3(v[6], v[7], v[8]) : new Vector3(one, one, one);
                Add(parts[1], new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], v[5]), s);
            }
        }

        private static bool Same(float a, float b) { return Math.Abs(a - b) < 0.0005f; }

        private static string N(float v, string format)
        {
            string s = v.ToString(format, CultureInfo.InvariantCulture);
            return s == "-0" ? "0" : s;
        }
    }
}
