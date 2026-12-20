#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.City
{
    /// <summary>Non-interactive cloud scenery outside the grid. Shared mesh patches grow wider toward the far clip plane.</summary>
    internal sealed class CloudHorizon
    {
        /// <summary>Seven rows keep the nearest banks at approximately one tile per silhouette.</summary>
        private const int Side = 7;

        /// <summary>Parent of the scenery, separate from the playable survey mask.</summary>
        private readonly GameObject _root = new GameObject("Cloud horizon");

        /// <summary>One combined patch reused with rotations throughout the backdrop.</summary>
        private readonly Mesh _patch = new Mesh { name = "Cloud patch" };

        /// <summary>Build expanding rings to cover even the camera's most distant rays.</summary>
        public CloudHorizon(CityGrid grid, Transform parent, Material floor, Material clouds)
        {
            _root.transform.SetParent(parent, false);
            BuildPatch();
            float left = 0f, bottom = 0f, right = grid.Width, top = grid.Height;
            for (float band = Side; left > -200f; band *= 2f)
            {
                Strip(left - band, bottom - band, right + band, bottom, floor, clouds);
                Strip(left - band, top, right + band, top + band, floor, clouds);
                Strip(left - band, bottom, left, top, floor, clouds);
                Strip(right, bottom, right + band, top, floor, clouds);
                left -= band;
                bottom -= band;
                top += band;
                right += band;
            }
        }

        /// <summary>Batch the existing palette meshes once. Keep the opaque backing if a model is unavailable.</summary>
        private void BuildPatch()
        {
            var pieces = new System.Collections.Generic.List<CombineInstance>(Side * Side);
            for (int i = 0; i < Side * Side; i++)
            {
                int x = i % Side, z = i / Side;
                uint seed = GroundVariants.Hash(x + 33, z + 11);
                var model = Resources.Load<GameObject>($"Models/common/cloud_bank_{1 + seed % 6}");
                if (model == null)
                {
                    continue;
                }

                Mesh mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                float px = x - 3f + ((seed >> 8 & 255) / 255f - 0.5f) * 0.43f;
                float pz = z - 3f + ((seed >> 16 & 255) / 255f - 0.5f) * 0.43f;
                float height = 0.26f + (seed >> 24) / 1900f;
                pieces.Add(new CombineInstance
                {
                    mesh = mesh,
                    transform = Matrix4x4.TRS(new Vector3(px, 0.035f, pz), Quaternion.Euler(0, seed % 360, 0),
                        new Vector3(1.65f, height / mesh.bounds.size.y, 1.50f)),
                });
            }

            if (pieces.Count > 0)
            {
                _patch.CombineMeshes(pieces.ToArray());
                _patch.UploadMeshData(true);
            }
        }

        /// <summary>Back each band with an opaque strip. Rotate patches independently to break up seams.</summary>
        private void Strip(float x, float z, float endX, float endZ, Material floor, Material clouds)
        {
            float width = endX - x, length = endZ - z;
            var basePlane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            PlaceholderArt.Destroy(basePlane.GetComponent<Collider>());
            basePlane.transform.SetParent(_root.transform, false);
            basePlane.transform.localPosition = new Vector3(x + width / 2, 0f, z + length / 2);
            basePlane.transform.localScale = new Vector3(width, 0.08f, length);
            basePlane.GetComponent<Renderer>().sharedMaterial = floor;
            int nx = Mathf.RoundToInt(width / Mathf.Min(width, length));
            int nz = Mathf.RoundToInt(length / Mathf.Min(width, length));
            for (int i = 0; i < nx * nz; i++)
            {
                var patch = new GameObject("Billows");
                patch.transform.SetParent(_root.transform, false);
                patch.transform.localPosition = new Vector3(x + (i % nx + 0.5f) * width / nx, 0f, z + (i / nx + 0.5f) * length / nz);
                uint turn = GroundVariants.Hash((int)x + i, (int)z) & 3;
                float sx = width / (nx * Side), sz = length / (nz * Side);
                patch.transform.localScale = turn % 2 == 0 ? new Vector3(sx, 1f, sz) : new Vector3(sz, 1f, sx);
                patch.transform.localRotation = Quaternion.Euler(0, 90 * turn, 0);
                patch.AddComponent<MeshFilter>().sharedMesh = _patch;
                patch.AddComponent<MeshRenderer>().sharedMaterial = clouds;
            }
        }

        /// <summary>Release the shared runtime mesh together with its instances.</summary>
        public void Destroy()
        {
            PlaceholderArt.Destroy(_root);
            PlaceholderArt.Destroy(_patch);
        }
    }
}
