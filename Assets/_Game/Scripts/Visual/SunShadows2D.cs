using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Finite, parallel ground shadows for the orthogonal JRPG camera.</summary>
[ExecuteAlways, DisallowMultipleComponent, DefaultExecutionOrder(100)]
public sealed class SunShadows2D : MonoBehaviour
{
    [Tooltip("Direction des ombres au sol. Le soleil est dans la direction opposee.")]
    public Vector2 shadowDirection = new Vector2(1, -.65f);
    [Tooltip("Longueur de l'ombre par rapport a la hauteur dessinee de l'objet.")]
    [Range(.1f, 3)] public float length = 1.35f;
    [Range(0, .7f)] public float opacity = .32f;
    public Color tint = new Color(.13f, .10f, .22f, 1);
    [Tooltip("Apres Ground (-3) et SurGround (-2), avant les objets (0).")]
    public int orderInLayer = -1;
    public Material shadowMaterial;
    public Material maskMaterial;
    public SunShadowFootprints cliffFootprints;

    sealed class Projection
    {
        public SpriteRenderer source;
        public GameObject gameObject;
        public MeshRenderer renderer;
        public Mesh mesh;
        public Vector3[] vertices = new Vector3[4];
        public Vector2[] uv = new Vector2[4];
        public Color[] colors = new Color[4];
        public readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        public bool cliff;
        public bool visible;
        public PlayerMovement player;
        public Vector4 clipPlane;
        public bool valid;
        public Sprite lastSprite;
        public Matrix4x4 lastSourceMatrix, lastSunMatrix;
        public Color lastSourceColor, lastTint;
        public Vector2 lastDirection;
        public float lastLength, lastOpacity;
        public bool lastFlipX, lastFlipY;
        public SunShadowFootprints.Profile lastProfile;
    }

    readonly Dictionary<SpriteRenderer, Projection> projections = new Dictionary<SpriteRenderer, Projection>();
    readonly List<SpriteRenderer> stale = new List<SpriteRenderer>();
    double nextDiscovery;
    static readonly int MainTex = Shader.PropertyToID("_MainTex");
    static readonly int WorldToClip = Shader.PropertyToID("_SunWorldToClip");
    static readonly int ClipPlane = Shader.PropertyToID("_SunClipPlane");
    readonly RaycastHit2D[] rayHits = new RaycastHit2D[32];
    RenderTexture mask;
    Rect maskRect;
    Mesh compositeMesh;
    MeshRenderer composite;
    CommandBuffer commands;
    bool maskDirty = true;
    public int ShadowCount => projections.Count;
    public RenderTexture ShadowMask => mask;

    void OnEnable() { nextDiscovery = 0; RefreshNow(); }
    void OnDisable() => Clear();
    void OnDestroy() => Clear();
    void LateUpdate()
    {
        if (Time.realtimeSinceStartupAsDouble >= nextDiscovery)
        {
            Discover();
            nextDiscovery = Time.realtimeSinceStartupAsDouble + 1;
        }
        foreach (var projection in projections.Values) UpdateProjection(projection);
        RenderUnion();
    }

    public void RefreshNow()
    {
        if (!isActiveAndEnabled || shadowMaterial == null || !gameObject.scene.IsValid()) return;
        Discover();
        foreach (var projection in projections.Values) { projection.valid = false; UpdateProjection(projection); }
        maskDirty = true;
        RenderUnion();
    }

    void Discover()
    {
        if (shadowMaterial == null || !gameObject.scene.IsValid() || !gameObject.scene.isLoaded) return;
        stale.Clear();
        foreach (var pair in projections)
            if (pair.Key == null || pair.Key.gameObject.scene != gameObject.scene) stale.Add(pair.Key);
        foreach (var source in stale)
        {
            Dispose(projections[source]);
            projections.Remove(source);
            maskDirty = true;
        }
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var source in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (source.sprite == null || projections.ContainsKey(source) || source.name.StartsWith("Ombre")) continue;
            var obstacle = source.GetComponentInParent<ModularObstacle>();
            bool solid = obstacle != null && obstacle.body == source && obstacle.GetComponentInChildren<Collider2D>() != null;
            bool player = source.GetComponentInParent<PlayerMovement>() != null;
            if (!solid && !player) continue;
            var go = new GameObject("Ombre solaire - " + source.name) { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = "Projection solaire", hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shadowMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var projection = new Projection { source = source, gameObject = go, renderer = renderer, mesh = mesh,
                cliff = obstacle != null && obstacle.kind == ModularObstacle.Kind.Cliff,
                player = source.GetComponentInParent<PlayerMovement>() };
            mesh.vertices = projection.vertices;
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            projections.Add(source, projection);
            renderer.enabled = false;
            maskDirty = true;
        }
    }

    void UpdateProjection(Projection p)
    {
        var source = p.source;
        bool visible = source != null && source.enabled && source.gameObject.activeInHierarchy && source.sprite != null && opacity > 0;
        p.renderer.enabled = false;
        if (visible != p.visible) maskDirty = true;
        p.visible = visible;
        if (!visible) return;
        p.renderer.sharedMaterial = shadowMaterial;
        p.renderer.sortingLayerID = source.sortingLayerID;
        p.renderer.sortingOrder = orderInLayer;
        var sprite = source.sprite;
        var clipPlane = CharacterClip(p);
        if (clipPlane != p.clipPlane) { p.clipPlane = clipPlane; maskDirty = true; }
        p.properties.SetVector(ClipPlane, clipPlane);
        var profile = p.cliff && cliffFootprints != null ? cliffFootprints.Find(sprite) : null;
        var sourceMatrix = source.transform.localToWorldMatrix;
        var sunMatrix = transform.worldToLocalMatrix;
        if (p.valid && p.lastSprite == sprite && p.lastSourceMatrix == sourceMatrix && p.lastSunMatrix == sunMatrix
            && p.lastSourceColor == source.color && p.lastTint == tint && p.lastDirection == shadowDirection
            && p.lastLength == length && p.lastOpacity == opacity && p.lastFlipX == source.flipX && p.lastFlipY == source.flipY
            && p.lastProfile == profile) return;
        p.valid = true;
        maskDirty = true;
        p.lastSprite = sprite;
        p.lastSourceMatrix = sourceMatrix;
        p.lastSunMatrix = sunMatrix;
        p.lastSourceColor = source.color;
        p.lastTint = tint;
        p.lastDirection = shadowDirection;
        p.lastLength = length;
        p.lastOpacity = opacity;
        p.lastFlipX = source.flipX;
        p.lastFlipY = source.flipY;
        p.lastProfile = profile;
        if (profile != null)
        {
            UpdateCliff(p, profile);
            return;
        }
        Resize(p, 1);
        var bounds = sprite.bounds;
        var left = source.transform.TransformPoint(new Vector3(bounds.min.x, bounds.min.y, 0));
        var right = source.transform.TransformPoint(new Vector3(bounds.max.x, bounds.min.y, 0));
        float height = source.transform.TransformVector(Vector3.up * bounds.size.y).magnitude;
        var direction = shadowDirection.sqrMagnitude > .001f ? shadowDirection.normalized : Vector2.down;
        var offset = (Vector3)(direction * height * Mathf.Max(.1f, length));
        p.vertices[0] = transform.InverseTransformPoint(left);
        p.vertices[1] = transform.InverseTransformPoint(right);
        p.vertices[2] = transform.InverseTransformPoint(right + offset);
        p.vertices[3] = transform.InverseTransformPoint(left + offset);

        var rect = sprite.textureRect;
        float u0 = rect.xMin / sprite.texture.width, u1 = rect.xMax / sprite.texture.width;
        float v0 = rect.yMin / sprite.texture.height, v1 = rect.yMax / sprite.texture.height;
        if (source.flipX) (u0, u1) = (u1, u0);
        if (source.flipY) (v0, v1) = (v1, v0);
        p.uv[0] = new Vector2(u0, v0);
        p.uv[1] = new Vector2(u1, v0);
        p.uv[2] = new Vector2(u1, v1);
        p.uv[3] = new Vector2(u0, v1);
        for (int i = 0; i < 4; i++)
        {
            var color = tint;
            color.a = Mathf.Clamp01(opacity) * source.color.a * (i < 2 ? 1 : .7f);
            p.colors[i] = color;
        }
        p.mesh.vertices = p.vertices;
        p.mesh.uv = p.uv;
        p.mesh.colors = p.colors;
        p.mesh.RecalculateBounds();
        p.properties.SetTexture(MainTex, sprite.texture);
        p.renderer.SetPropertyBlock(p.properties);
    }

    void UpdateCliff(Projection p, SunShadowFootprints.Profile profile)
    {
        var source = p.source;
        var sprite = source.sprite;
        var bounds = sprite.bounds;
        var rect = sprite.textureRect;
        int columns = profile.bottom.Length;
        Resize(p, columns + 1);
        float pixelWidth = bounds.size.x / columns, pixelHeight = bounds.size.y / profile.height;
        float worldPixelHeight = source.transform.TransformVector(Vector3.up * pixelHeight).magnitude;
        var direction = shadowDirection.sqrMagnitude > .001f ? shadowDirection.normalized : Vector2.down;
        var projectedPixel = (Vector3)(direction * worldPixelHeight * Mathf.Max(.1f, length));
        // Samples sit on pixel centres. Adjacent strips share identical edges,
        // including on a stepped foot, so the projected silhouette has no cracks.
        for (int strip = 0; strip <= columns; strip++)
        {
            int index = strip * 4;
            SetEdge(index, index + 3, strip == 0 ? 0 : strip - .5f, Mathf.Max(0, strip - 1));
            SetEdge(index + 1, index + 2, strip == columns ? columns : strip + .5f, Mathf.Min(columns - 1, strip));
            for (int corner = 0; corner < 4; corner++)
            {
                var color = tint;
                color.a = Mathf.Clamp01(opacity) * source.color.a * (corner < 2 ? 1 : .7f);
                p.colors[index + corner] = color;
            }
        }
        p.mesh.vertices = p.vertices;
        p.mesh.uv = p.uv;
        p.mesh.colors = p.colors;
        p.mesh.RecalculateBounds();
        p.properties.SetTexture(MainTex, sprite.texture);
        p.renderer.SetPropertyBlock(p.properties);

        void SetEdge(int lower, int upper, float pixelX, int column)
        {
            int row = profile.bottom[column] >= 0 ? (source.flipY ? profile.height - 1 - profile.top[column] : profile.bottom[column]) : 0;
            float x = source.flipX ? bounds.max.x - pixelX * pixelWidth : bounds.min.x + pixelX * pixelWidth;
            float footY = bounds.min.y + (row + .5f) * pixelHeight;
            var foot = source.transform.TransformPoint(new Vector3(x, footY, 0));
            p.vertices[lower] = transform.InverseTransformPoint(foot - projectedPixel * .5f);
            p.vertices[upper] = transform.InverseTransformPoint(foot + projectedPixel * (profile.height - row - .5f));
            float u = (rect.xMin + pixelX) / sprite.texture.width;
            float v0 = source.flipY ? rect.yMax - row : rect.yMin + row;
            float v1 = source.flipY ? rect.yMin : rect.yMax;
            p.uv[lower] = new Vector2(u, v0 / sprite.texture.height);
            p.uv[upper] = new Vector2(u, v1 / sprite.texture.height);
        }
    }

    static void Resize(Projection p, int quads)
    {
        if (p.vertices.Length == quads * 4) return;
        p.vertices = new Vector3[quads * 4];
        p.uv = new Vector2[quads * 4];
        p.colors = new Color[quads * 4];
        var triangles = new int[quads * 6];
        for (int q = 0; q < quads; q++)
        {
            int v = q * 4, t = q * 6;
            triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
            triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
        }
        p.mesh.Clear();
        p.mesh.vertices = p.vertices;
        p.mesh.triangles = triangles;
    }

    Vector4 CharacterClip(Projection p)
    {
        if (p.player == null) return Vector4.zero;
        var source = p.source;
        var bounds = source.sprite.bounds;
        Vector2 origin = source.transform.TransformPoint(new Vector3(bounds.center.x, bounds.min.y, 0));
        Vector2 direction = shadowDirection.sqrMagnitude > .001f ? shadowDirection.normalized : Vector2.down;
        float distance = source.transform.TransformVector(Vector3.up * bounds.size.y).magnitude * Mathf.Max(.1f, length);
        var filter = new ContactFilter2D { useTriggers = false };
        int count = gameObject.scene.GetPhysicsScene2D().Raycast(origin, direction, distance, filter, rayHits);
        float nearest = distance;
        bool blocked = false;
        for (int i = 0; i < count; i++)
        {
            var hit = rayHits[i];
            if (hit.collider == null || hit.collider.gameObject.scene != gameObject.scene
                || hit.collider.transform.IsChildOf(p.player.transform)) continue;
            if (hit.distance <= nearest) { nearest = hit.distance; blocked = true; }
        }
        return blocked ? new Vector4(direction.x, direction.y, Vector2.Dot(origin, direction) + nearest, 1) : Vector4.zero;
    }

    void Clear()
    {
        foreach (var p in projections.Values) Dispose(p);
        projections.Clear();
        if (composite != null) Release(composite.gameObject);
        if (compositeMesh != null) Release(compositeMesh);
        if (mask != null) { mask.Release(); Release(mask); }
        commands?.Release();
        commands = null;
        composite = null;
        compositeMesh = null;
        mask = null;
        maskDirty = true;
    }

    void RenderUnion()
    {
        if (maskMaterial == null || shadowMaterial == null) return;
        if (!maskDirty && composite != null) return;
        bool any = false;
        var bounds = new Bounds();
        foreach (var p in projections.Values)
        {
            if (!p.visible) continue;
            var b = p.mesh.bounds;
            foreach (var corner in new[] { new Vector3(b.min.x, b.min.y), new Vector3(b.max.x, b.min.y), new Vector3(b.max.x, b.max.y), new Vector3(b.min.x, b.max.y) })
            {
                var world = transform.TransformPoint(corner);
                if (!any) { bounds = new Bounds(world, Vector3.zero); any = true; }
                else bounds.Encapsulate(world);
            }
        }
        if (!any) { if (composite != null) composite.enabled = false; return; }
        if (mask == null || !maskRect.Contains(bounds.min) || !maskRect.Contains(bounds.max))
        {
            maskRect = Rect.MinMaxRect(Mathf.Floor(bounds.min.x) - 4, Mathf.Floor(bounds.min.y) - 4,
                Mathf.Ceil(bounds.max.x) + 4, Mathf.Ceil(bounds.max.y) + 4);
            float resolution = Mathf.Min(70, 4096f / Mathf.Max(maskRect.width, maskRect.height));
            if (mask != null) { mask.Release(); Release(mask); }
            mask = new RenderTexture(Mathf.Max(64, Mathf.CeilToInt(maskRect.width * resolution)),
                Mathf.Max(64, Mathf.CeilToInt(maskRect.height * resolution)), 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                { name = "Union des ombres solaires", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            mask.Create();
        }
        if (composite == null)
        {
            var go = new GameObject("Ombres solaires - union") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(transform, false);
            compositeMesh = new Mesh { name = "Surface des ombres solaires", hideFlags = HideFlags.HideAndDontSave };
            go.AddComponent<MeshFilter>().sharedMesh = compositeMesh;
            composite = go.AddComponent<MeshRenderer>();
            composite.shadowCastingMode = ShadowCastingMode.Off;
            composite.receiveShadows = false;
            composite.lightProbeUsage = LightProbeUsage.Off;
            composite.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        composite.enabled = true;
        composite.sharedMaterial = shadowMaterial;
        composite.sortingLayerID = 0;
        composite.sortingOrder = orderInLayer;
        compositeMesh.vertices = new[] {
            transform.InverseTransformPoint(new Vector3(maskRect.xMin, maskRect.yMin)),
            transform.InverseTransformPoint(new Vector3(maskRect.xMax, maskRect.yMin)),
            transform.InverseTransformPoint(new Vector3(maskRect.xMax, maskRect.yMax)),
            transform.InverseTransformPoint(new Vector3(maskRect.xMin, maskRect.yMax)) };
        compositeMesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        compositeMesh.colors = new[] { tint, tint, tint, tint };
        compositeMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        compositeMesh.RecalculateBounds();
        var properties = new MaterialPropertyBlock();
        properties.SetTexture(MainTex, mask);
        composite.SetPropertyBlock(properties);
        if (commands == null) commands = new CommandBuffer { name = "Union solaire sans cumul" };
        commands.Clear();
        commands.SetRenderTarget(mask);
        commands.ClearRenderTarget(false, true, Color.clear);
        var projection = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(maskRect.xMin, maskRect.xMax, maskRect.yMin, maskRect.yMax, -100, 100), true);
        foreach (var p in projections.Values)
        {
            if (!p.visible) continue;
            p.properties.SetMatrix(WorldToClip, projection);
            commands.DrawMesh(p.mesh, transform.localToWorldMatrix, maskMaterial, 0, 0, p.properties);
        }
        Graphics.ExecuteCommandBuffer(commands);
        maskDirty = false;
    }

    static void Release(Object value)
    {
        if (Application.isPlaying) Destroy(value);
        else DestroyImmediate(value);
    }
    static void Dispose(Projection p)
    {
        if (p.renderer != null) p.renderer.enabled = false;
        if (Application.isPlaying) { Destroy(p.gameObject); Destroy(p.mesh); }
        else { DestroyImmediate(p.gameObject); DestroyImmediate(p.mesh); }
    }
}
