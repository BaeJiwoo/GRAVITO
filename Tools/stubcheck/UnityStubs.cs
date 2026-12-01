// Minimal signature stubs of the Unity API used by GRAVITO.
// Purpose: type-check the project with Mono's mcs outside Unity (no runtime behaviour).
// Not part of the Unity project (lives outside Assets/).
#pragma warning disable 0067, 0649, 0626, 0824, 0414
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public HideFlags hideFlags;
        public static void Destroy(Object o) { }
        public static void Destroy(Object o, float t) { }
        public static void DestroyImmediate(Object o) { }
        public static void DontDestroyOnLoad(Object o) { }
        public static T Instantiate<T>(T o) where T : Object { return o; }
        public static T FindFirstObjectByType<T>() where T : Object { return null; }
        public static T FindObjectOfType<T>() where T : Object { return null; }
        public static T[] FindObjectsOfType<T>() where T : Object { return null; }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object { return null; }
        public static implicit operator bool(Object o) { return o != null; }
        public int GetInstanceID() { return 0; }
    }
    public enum FindObjectsSortMode { None, InstanceID }
    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }

    public class Component : Object
    {
        public Transform transform;
        public GameObject gameObject;
        public string tag;
        public T GetComponent<T>() { return default(T); }
        public T GetComponentInChildren<T>() { return default(T); }
        public T GetComponentInParent<T>() { return default(T); }
        public T[] GetComponentsInChildren<T>(bool inactive) { return null; }
        public bool TryGetComponent<T>(out T c) { c = default(T); return false; }
    }
    public class Behaviour : Component { public bool enabled; public bool isActiveAndEnabled; }
    public class MonoBehaviour : Behaviour
    {
        public void Invoke(string m, float t) { }
        public Coroutine StartCoroutine(System.Collections.IEnumerator e) { return null; }
        public void StopAllCoroutines() { }
        public bool useGUILayout;
    }
    public class Coroutine { }
    public class WaitForSecondsRealtime { public WaitForSecondsRealtime(float t) { } }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject { return null; } }

    public sealed class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public GameObject(string name, params Type[] components) { }
        public Transform transform;
        public int layer;
        public bool activeSelf;
        public bool activeInHierarchy;
        public string tag;
        public UnityEngine.SceneManagement.Scene scene;
        public void SetActive(bool v) { }
        public T AddComponent<T>() where T : Component { return null; }
        public Component AddComponent(Type t) { return null; }
        public T GetComponent<T>() { return default(T); }
        public T GetComponentInChildren<T>() { return default(T); }
        public bool TryGetComponent<T>(out T c) { c = default(T); return false; }
        public static GameObject CreatePrimitive(PrimitiveType t) { return null; }
        public static GameObject Find(string n) { return null; }
    }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public class Transform : Component, System.Collections.IEnumerable
    {
        public Vector3 position, localPosition, localScale, eulerAngles, localEulerAngles, forward, up, right, lossyScale;
        public Quaternion rotation, localRotation;
        public Transform parent;
        public int childCount;
        public void SetParent(Transform p) { }
        public void SetParent(Transform p, bool worldPositionStays) { }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { }
        public Vector3 TransformPoint(Vector3 p) { return p; }
        public Vector3 InverseTransformPoint(Vector3 p) { return p; }
        public Vector3 TransformDirection(Vector3 p) { return p; }
        public Transform GetChild(int i) { return null; }
        public void LookAt(Vector3 p) { }
        public void Rotate(Vector3 e) { }
        public void SetAsLastSibling() { }
        public void SetAsFirstSibling() { }
        public System.Collections.IEnumerator GetEnumerator() { return null; }
    }
    public class RectTransform : Transform
    {
        public Vector2 anchorMin, anchorMax, anchoredPosition, sizeDelta, pivot, offsetMin, offsetMax;
        public Rect rect;
        public void SetSizeWithCurrentAnchors(RectTransform.Axis a, float s) { }
        public void GetWorldCorners(Vector3[] c) { }
        public enum Axis { Horizontal, Vertical }
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero, one, up, down, left, right;
        public float magnitude { get { return 0; } }
        public float sqrMagnitude { get { return 0; } }
        public Vector2 normalized { get { return this; } }
        public static float Dot(Vector2 a, Vector2 b) { return 0; }
        public static float Distance(Vector2 a, Vector2 b) { return 0; }
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { return a; }
        public static Vector2 ClampMagnitude(Vector2 a, float m) { return a; }
        public static Vector2 Min(Vector2 a, Vector2 b) { return a; }
        public static Vector2 Max(Vector2 a, Vector2 b) { return a; }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return a; }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return a; }
        public static Vector2 operator -(Vector2 a) { return a; }
        public static Vector2 operator *(Vector2 a, float b) { return a; }
        public static Vector2 operator *(float b, Vector2 a) { return a; }
        public static Vector2 operator *(Vector2 a, Vector2 b) { return a; }
        public static Vector2 operator /(Vector2 a, float b) { return a; }
        public static bool operator ==(Vector2 a, Vector2 b) { return true; }
        public static bool operator !=(Vector2 a, Vector2 b) { return false; }
        public static implicit operator Vector3(Vector2 v) { return new Vector3(); }
        public static implicit operator Vector2(Vector3 v) { return new Vector2(); }
        public override bool Equals(object o) { return false; }
        public override int GetHashCode() { return 0; }
    }
    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero, one, up, down, forward, back, left, right;
        public float magnitude { get { return 0; } }
        public float sqrMagnitude { get { return 0; } }
        public Vector3 normalized { get { return this; } }
        public static Vector3 Cross(Vector3 a, Vector3 b) { return a; }
        public static float Dot(Vector3 a, Vector3 b) { return 0; }
        public static float Distance(Vector3 a, Vector3 b) { return 0; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a; }
        public static Vector3 Normalize(Vector3 a) { return a; }
        public static Vector3 Scale(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator -(Vector3 a) { return a; }
        public static Vector3 operator *(Vector3 a, float b) { return a; }
        public static Vector3 operator *(float b, Vector3 a) { return a; }
        public static Vector3 operator /(Vector3 a, float b) { return a; }
        public static bool operator ==(Vector3 a, Vector3 b) { return true; }
        public static bool operator !=(Vector3 a, Vector3 b) { return false; }
        public override bool Equals(object o) { return false; }
        public override int GetHashCode() { return 0; }
    }
    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static implicit operator Vector4(Vector3 v) { return new Vector4(); }
        public static implicit operator Vector4(Vector2 v) { return new Vector4(); }
    }
    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity;
        public Vector3 eulerAngles;
        public static Quaternion Euler(float x, float y, float z) { return identity; }
        public static Quaternion Euler(Vector3 e) { return identity; }
        public static Quaternion LookRotation(Vector3 f) { return identity; }
        public static Quaternion LookRotation(Vector3 f, Vector3 u) { return identity; }
        public static Quaternion AngleAxis(float a, Vector3 axis) { return identity; }
        public static Quaternion operator *(Quaternion a, Quaternion b) { return a; }
        public static Vector3 operator *(Quaternion a, Vector3 b) { return b; }
    }
    public struct Matrix4x4
    {
        public static Matrix4x4 identity;
        public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) { return identity; }
        public Vector3 MultiplyPoint3x4(Vector3 p) { return p; }
    }
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float xMin { get { return 0; } set { } }
        public float xMax { get { return 0; } set { } }
        public float yMin { get { return 0; } set { } }
        public float yMax { get { return 0; } set { } }
        public Vector2 center { get { return new Vector2(); } set { } }
        public Vector2 min { get { return new Vector2(); } }
        public Vector2 max { get { return new Vector2(); } }
        public Vector2 size { get { return new Vector2(); } }
        public bool Contains(Vector2 p) { return false; }
        public static Rect MinMaxRect(float a, float b, float c, float d) { return new Rect(); }
        public static bool operator ==(Rect a, Rect b) { return true; }
        public static bool operator !=(Rect a, Rect b) { return false; }
        public override bool Equals(object o) { return false; }
        public override int GetHashCode() { return 0; }
    }
    public struct Bounds
    {
        public Bounds(Vector3 c, Vector3 s) { center = c; size = s; extents = s; }
        public Vector3 center, size, extents;
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public static Color white, black, clear, cyan, red, gray;
        public static Color Lerp(Color a, Color b, float t) { return a; }
        public static Color operator *(Color a, float b) { return a; }
        public static Color operator *(Color a, Color b) { return a; }
        public static Color operator +(Color a, Color b) { return a; }
        public static implicit operator Color(Color32 c) { return new Color(); }
        public static implicit operator Vector4(Color c) { return new Vector4(); }
        public static bool operator ==(Color a, Color b) { return true; }
        public static bool operator !=(Color a, Color b) { return false; }
        public override bool Equals(object o) { return false; }
        public override int GetHashCode() { return 0; }
    }
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color32(Color c) { return new Color32(); }
    }

    public static class Mathf
    {
        public const float PI = 3.14159f, Deg2Rad = 0.0174533f, Rad2Deg = 57.2958f, Epsilon = 1e-45f, Infinity = float.PositiveInfinity;
        public static float Sqrt(float f) { return f; }
        public static float Pow(float f, float p) { return f; }
        public static float Exp(float f) { return f; }
        public static float Log(float f) { return f; }
        public static float Sin(float f) { return f; }
        public static float Cos(float f) { return f; }
        public static float Atan2(float y, float x) { return y; }
        public static float Abs(float f) { return f; }
        public static int Abs(int f) { return f; }
        public static float Min(float a, float b) { return a; }
        public static float Max(float a, float b) { return a; }
        public static int Min(int a, int b) { return a; }
        public static int Max(int a, int b) { return a; }
        public static float Clamp(float v, float a, float b) { return v; }
        public static int Clamp(int v, int a, int b) { return v; }
        public static float Clamp01(float v) { return v; }
        public static float Lerp(float a, float b, float t) { return a; }
        public static float InverseLerp(float a, float b, float t) { return a; }
        public static float SmoothStep(float a, float b, float t) { return a; }
        public static float Repeat(float a, float b) { return a; }
        public static float PingPong(float a, float b) { return a; }
        public static float MoveTowards(float a, float b, float d) { return a; }
        public static float SmoothDamp(float a, float b, ref float v, float t) { return a; }
        public static bool Approximately(float a, float b) { return true; }
        public static int RoundToInt(float f) { return 0; }
        public static int FloorToInt(float f) { return 0; }
        public static int CeilToInt(float f) { return 0; }
        public static float Floor(float f) { return f; }
        public static float Round(float f) { return f; }
        public static float Sign(float f) { return f; }
    }
    public static class Random { public static float value; public static float Range(float a, float b) { return a; } public static int Range(int a, int b) { return a; } }

    public static class Time
    {
        public static float deltaTime, unscaledDeltaTime, fixedDeltaTime, time, unscaledTime, timeScale, realtimeSinceStartup, smoothDeltaTime, fixedTime;
        public static int frameCount;
    }
    public static class Application
    {
        public static bool isPlaying, isMobilePlatform, isEditor, runInBackground;
        public static event UnityEngine.LogCallback logMessageReceivedThreaded;
        public static int targetFrameRate;
        public static RuntimePlatform platform;
    }
    public enum RuntimePlatform { WindowsEditor, Android, IPhonePlayer }
    public static class Debug
    {
        public static void Log(object o) { }
        public static void LogWarning(object o) { }
        public static void LogError(object o) { }
    }
    public static class GUI
    {
        public static Color color;
        public static void Box(Rect r, string t) { }
    }
    public static class Gizmos
    {
        public static Color color;
        public static void DrawWireSphere(Vector3 c, float r) { }
        public static void DrawWireCube(Vector3 c, Vector3 s) { }
        public static void DrawLine(Vector3 a, Vector3 b) { }
    }
    public static class Screen
    {
        public static int width, height;
        public static float dpi;
        public static Rect safeArea;
        public static ScreenOrientation orientation;
        public static bool autorotateToPortrait, autorotateToPortraitUpsideDown, autorotateToLandscapeLeft, autorotateToLandscapeRight;
    }
    public enum ScreenOrientation { Portrait, PortraitUpsideDown, LandscapeLeft, LandscapeRight, AutoRotation }
    public static class Input
    {
        public static Vector3 mousePosition;
        public static int touchCount;
        public static bool mousePresent;
        public static bool multiTouchEnabled;
        public static Vector2 mouseScrollDelta;
        public static Touch GetTouch(int i) { return new Touch(); }
        public static bool GetMouseButtonDown(int b) { return false; }
        public static bool GetMouseButton(int b) { return false; }
        public static bool GetMouseButtonUp(int b) { return false; }
        public static bool GetKeyDown(KeyCode k) { return false; }
        public static bool GetKey(KeyCode k) { return false; }
    }
    public struct Touch { public int fingerId; public Vector2 position; public TouchPhase phase; }
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
    public enum KeyCode { None, Space, R, V, Delete, Backspace, Alpha1, Alpha2, Alpha3, Escape, P, Tab, LeftShift, RightShift, F, B, N, F1, LeftBracket, RightBracket, LeftArrow, RightArrow, UpArrow, DownArrow, Comma, Period, Return }

    public class Camera : Behaviour
    {
        public static Camera main;
        public float fieldOfView, nearClipPlane, farClipPlane, aspect, orthographicSize, depth;
        public bool orthographic, allowHDR, allowMSAA;
        public CameraClearFlags clearFlags;
        public Color backgroundColor;
        public int pixelWidth, pixelHeight, cullingMask;
        public DepthTextureMode depthTextureMode;
        public Ray ScreenPointToRay(Vector3 p) { return new Ray(); }
        public Vector3 WorldToViewportPoint(Vector3 p) { return p; }
        public Vector3 WorldToScreenPoint(Vector3 p) { return p; }
        public Vector3 ViewportToWorldPoint(Vector3 p) { return p; }
        public RenderTexture targetTexture;
        public void Render() { }
    }
    public enum CameraClearFlags { Skybox, SolidColor, Depth, Nothing }
    [Flags] public enum DepthTextureMode { None = 0, Depth = 1 }
    public struct Ray { public Vector3 origin, direction; public Ray(Vector3 o, Vector3 d) { origin = o; direction = d; } public Vector3 GetPoint(float t) { return origin; } }
    public struct Plane { public Plane(Vector3 n, float d) { } public bool Raycast(Ray r, out float e) { e = 0; return false; } }

    // ---- audio
    public sealed class AudioClip : Object { }
    public sealed class AudioListener : Behaviour { }
    public sealed class AudioSource : Behaviour
    {
        public AudioClip clip { get; set; }
        public bool loop { get; set; }
        public bool playOnAwake { get; set; }
        public float spatialBlend { get; set; }
        public float volume { get; set; }
        public void Play() { }
        public void Stop() { }
        public void PlayOneShot(AudioClip clip) { }
    }

    // ---- 2D physics
    public class Rigidbody2D : Component
    {
        public Vector2 position, velocity, linearVelocity;
        public float gravityScale, mass, angularVelocity, drag, linearDamping;
        public bool simulated, isKinematic;
        public RigidbodyType2D bodyType;
        public RigidbodyInterpolation2D interpolation;
        public CollisionDetectionMode2D collisionDetectionMode;
        public RigidbodyConstraints2D constraints;
        public void AddForce(Vector2 f) { }
        public void MovePosition(Vector2 p) { }
    }
    public enum RigidbodyType2D { Dynamic, Kinematic, Static }
    public enum RigidbodyInterpolation2D { None, Interpolate, Extrapolate }
    public enum CollisionDetectionMode2D { Discrete, Continuous }
    [Flags] public enum RigidbodyConstraints2D { None = 0, FreezeRotation = 4 }
    public class Collider2D : Behaviour { public bool isTrigger; public PhysicsMaterial2D sharedMaterial; public Vector2 offset; public Rigidbody2D attachedRigidbody; }
    public class CircleCollider2D : Collider2D { public float radius; }
    public class BoxCollider2D : Collider2D { public Vector2 size; }
    public class PolygonCollider2D : Collider2D { public int pathCount; public Vector2[] points; public void SetPath(int i, Vector2[] p) { } public bool OverlapPoint(Vector2 p) { return false; } }
    public class PhysicsMaterial2D : Object { public PhysicsMaterial2D() { } public PhysicsMaterial2D(string n) { } public float bounciness, friction; }
    public struct RaycastHit2D
    {
        public Vector2 point, normal, centroid;
        public float distance, fraction;
        public Collider2D collider;
        public static implicit operator bool(RaycastHit2D h) { return false; }
    }
    public struct ContactFilter2D { public bool useTriggers; public void SetLayerMask(LayerMask m) { } }
    public struct LayerMask { public int value; public static implicit operator int(LayerMask m) { return 0; } public static implicit operator LayerMask(int i) { return new LayerMask(); } }
    public static class Physics2D
    {
        public static Vector2 gravity;
        public static bool queriesHitTriggers, queriesStartInColliders;
        public static RaycastHit2D CircleCast(Vector2 o, float r, Vector2 d, float dist, int mask) { return new RaycastHit2D(); }
        public static Collider2D OverlapCircle(Vector2 p, float r, int mask) { return null; }
        public static Collider2D OverlapPoint(Vector2 p, int mask) { return null; }
    }

    // ---- rendering
    public class Shader : Object
    {
        public static Shader Find(string n) { return null; }
        public static int PropertyToID(string n) { return 0; }
        public bool isSupported;
        public static void SetGlobalFloat(int id, float v) { }
        public static void SetGlobalVector(int id, Vector4 v) { }
    }
    public class Material : Object
    {
        public Material(Shader s) { }
        public Material(Material m) { }
        public Shader shader;
        public Color color;
        public int renderQueue;
        public void SetColor(string n, Color c) { }
        public void SetColor(int n, Color c) { }
        public void SetFloat(string n, float f) { }
        public void SetFloat(int n, float f) { }
        public void SetVector(string n, Vector4 v) { }
        public void SetVector(int n, Vector4 v) { }
        public void SetTexture(string n, Texture t) { }
        public void SetTexture(int n, Texture t) { }
        public bool HasProperty(string n) { return false; }
        public void EnableKeyword(string k) { }
        public void DisableKeyword(string k) { }
    }
    public class MaterialPropertyBlock
    {
        public void SetColor(int n, Color c) { }
        public void SetFloat(int n, float f) { }
        public void Clear() { }
    }
    public class Texture : Object { public int width, height; public FilterMode filterMode; public TextureWrapMode wrapMode; }
    public class Texture2D : Texture
    {
        public Texture2D(int w, int h) { }
        public Texture2D(int w, int h, TextureFormat f, bool mip) { }
        public void SetPixel(int x, int y, Color c) { }
        public void SetPixels32(Color32[] c) { }
        public void SetPixels(Color[] c) { }
        public void Apply() { }
        public void Apply(bool a, bool b) { }
        public void ReadPixels(Rect r, int x, int y) { }
        public byte[] EncodeToPNG() { return null; }
        public static Texture2D whiteTexture;
    }
    public enum TextureFormat { RGBA32, ARGB32, Alpha8, RGB24 }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp }
    public class RenderTexture : Texture
    {
        public RenderTexture(int w, int h, int d, RenderTextureFormat f) { }
        public static RenderTexture active;
        public void Release() { }
        public static RenderTexture GetTemporary(int w, int h, int d, RenderTextureFormat f) { return null; }
        public static void ReleaseTemporary(RenderTexture r) { }
        public RenderTextureFormat format;
    }
    public enum RenderTextureFormat { Default, ARGBHalf, DefaultHDR, ARGB32 }
    public static class SystemInfo
    {
        public static bool SupportsRenderTextureFormat(RenderTextureFormat f) { return true; }
        public static bool supportsComputeShaders;
        public static string graphicsDeviceName;
    }
    public static class Graphics
    {
        public static void Blit(Texture s, RenderTexture d) { }
        public static void Blit(Texture s, RenderTexture d, Material m, int pass) { }
        public static void Blit(Texture s, RenderTexture d, Material m) { }
    }
    public class Sprite : Object
    {
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType m, Vector4 border) { return null; }
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot) { return null; }
    }
    public enum SpriteMeshType { FullRect, Tight }
    public enum MeshTopology { Triangles, Quads, Lines, LineStrip, Points }

    public class Mesh : Object
    {
        public Mesh() { }
        public Vector3[] vertices, normals;
        public int[] triangles;
        public Vector2[] uv;
        public Color32[] colors32;
        public Bounds bounds;
        public UnityEngine.Rendering.IndexFormat indexFormat;
        public int vertexCount;
        public void SetVertices(Vector3[] v) { }
        public void SetVertices(List<Vector3> v) { }
        public void SetColors(Color32[] c) { }
        public void SetColors(List<Color32> c) { }
        public void SetColors(Color[] c) { }
        public void SetColors(List<Color> c) { }
        public void SetUVs(int ch, Vector2[] uv) { }
        public void SetUVs(int ch, List<Vector2> uv) { }
        public void SetUVs(int ch, Vector4[] uv) { }
        public void SetUVs(int ch, List<Vector4> uv) { }
        public void SetNormals(Vector3[] n) { }
        public void SetNormals(List<Vector3> n) { }
        public void SetTriangles(int[] t, int sub) { }
        public void SetTriangles(List<int> t, int sub) { }
        public void SetIndices(int[] i, MeshTopology t, int sub) { }
        public void SetIndices(List<int> i, MeshTopology t, int sub) { }
        public void RecalculateNormals() { }
        public void RecalculateBounds() { }
        public void MarkDynamic() { }
        public void Clear() { }
        public void UploadMeshData(bool b) { }
    }
    public class MeshFilter : Component { public Mesh sharedMesh, mesh; }
    public class Renderer : Component
    {
        public Material sharedMaterial, material;
        public Material[] sharedMaterials;
        public bool enabled;
        public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode;
        public bool receiveShadows;
        public int sortingOrder;
        public void SetPropertyBlock(MaterialPropertyBlock b) { }
        public Bounds bounds;
    }
    public class MeshRenderer : Renderer { }
    public class LineRenderer : Renderer
    {
        public int positionCount;
        public bool useWorldSpace, loop;
        public float startWidth, endWidth, widthMultiplier;
        public Color startColor, endColor;
        public AnimationCurve widthCurve;
        public Gradient colorGradient;
        public LineTextureMode textureMode;
        public LineAlignment alignment;
        public int numCapVertices, numCornerVertices;
        public void SetPosition(int i, Vector3 p) { }
        public void SetPositions(Vector3[] p) { }
    }
    public class TrailRenderer : Renderer
    {
        public float time, startWidth, endWidth, widthMultiplier, minVertexDistance;
        public bool emitting, autodestruct;
        public AnimationCurve widthCurve;
        public Gradient colorGradient;
        public LineTextureMode textureMode;
        public LineAlignment alignment;
        public int numCapVertices;
        public void Clear() { }
    }
    public enum LineTextureMode { Stretch, Tile, DistributePerSegment, RepeatPerSegment }
    public enum LineAlignment { View, TransformZ, Local }
    public class AnimationCurve
    {
        public AnimationCurve(params Keyframe[] k) { }
        public static AnimationCurve Linear(float a, float b, float c, float d) { return null; }
        public static AnimationCurve EaseInOut(float a, float b, float c, float d) { return null; }
    }
    public struct Keyframe { public Keyframe(float t, float v) { } }
    public class Gradient
    {
        public void SetKeys(GradientColorKey[] c, GradientAlphaKey[] a) { }
        public GradientMode mode;
    }
    public enum GradientMode { Blend, Fixed }
    public struct GradientColorKey { public GradientColorKey(Color c, float t) { } }
    public struct GradientAlphaKey { public GradientAlphaKey(float a, float t) { } }

    public class Font : Object { public Material material; public bool dynamic; }
    public static class Resources
    {
        public static T GetBuiltinResource<T>(string path) where T : Object { return null; }
        public static T Load<T>(string path) where T : Object { return null; }
    }

    // ---- attributes
    public class SerializeField : Attribute { }
    public class HideInInspector : Attribute { }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public class SpaceAttribute : Attribute { public SpaceAttribute() { } public SpaceAttribute(float h) { } }
    public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public class MinAttribute : Attribute { public MinAttribute(float a) { } }
    public class TextAreaAttribute : Attribute { }
    public class DisallowMultipleComponent : Attribute { }
    public class ExecuteAlways : Attribute { }
    public class ExecuteInEditMode : Attribute { }
    public class ImageEffectAllowedInSceneView : Attribute { }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    public class AddComponentMenu : Attribute { public AddComponentMenu(string s) { } }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    public class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform r, Vector2 s, Camera c, out Vector2 l) { l = new Vector2(); return false; }
    }
    public class Canvas : Behaviour { public RenderMode renderMode; public int sortingOrder; public bool pixelPerfect, isRootCanvas; public float scaleFactor, planeDistance; public Camera worldCamera; public static void ForceUpdateCanvases() { } }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public sealed class CanvasRenderer : Component { public void SetAlpha(float a) { } public float GetAlpha() { return 1f; } public void SetColor(Color c) { } }
    public class CanvasGroup : Behaviour { public float alpha; public bool interactable, blocksRaycasts; }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On }
    public enum IndexFormat { UInt16, UInt32 }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        public string name, path;
        public int buildIndex;
        public int handle { get { return 0; } }
        public bool IsValid() { return true; }
    }
    public enum LoadSceneMode { Single, Additive }
    public static class SceneManager
    {
        public static event UnityEngine.Events.UnityAction<Scene, LoadSceneMode> sceneLoaded;
        public static void LoadScene(string n) { }
        public static void LoadScene(int i) { }
        public static Scene GetActiveScene() { return new Scene(); }
        public static int sceneCountInBuildSettings;
    }
    public static class SceneUtility { public static int GetBuildIndexByScenePath(string p) { return 0; } }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T>(T a);
    public delegate void UnityAction<T0, T1>(T0 arg0, T1 arg1);
    public class UnityEvent { public void AddListener(UnityAction a) { } public void RemoveAllListeners() { } }
    public class UnityEvent<T> { public void AddListener(UnityAction<T> a) { } public void RemoveAllListeners() { } }
}

namespace UnityEngine.EventSystems
{
    public class UIBehaviour : MonoBehaviour { }
    public class EventSystem : UIBehaviour
    {
        public static EventSystem current;
        public bool IsPointerOverGameObject() { return false; }
        public bool IsPointerOverGameObject(int id) { return false; }
        public void RaycastAll(PointerEventData d, List<RaycastResult> r) { }
    }
    public class BaseInputModule : UIBehaviour { }
    public class StandaloneInputModule : BaseInputModule { }
    public class BaseEventData { }
    public class PointerEventData : BaseEventData { public PointerEventData(EventSystem e) { } public Vector2 position; }
    public struct RaycastResult { public GameObject gameObject; }
}

namespace UnityEngine.UI
{
    using UnityEngine.Events;
    using UnityEngine.EventSystems;
    public class Graphic : UIBehaviour
    {
        public Color color; public bool raycastTarget; public RectTransform rectTransform; public Material material;
        public CanvasRenderer canvasRenderer { get { return null; } }
        protected virtual void OnPopulateMesh(VertexHelper vh) { }
        public virtual void SetVerticesDirty() { }
        public virtual void SetAllDirty() { }
        public Rect GetPixelAdjustedRect() { return new Rect(); }
        public virtual void CrossFadeColor(Color c, float d, bool i, bool a) { }
    }
    public class MaskableGraphic : Graphic { public bool maskable; }
    public class VertexHelper
    {
        public int currentVertCount { get { return 0; } }
        public void Clear() { }
        public void AddVert(Vector3 position, Color32 color, Vector4 uv0) { }
        public void AddTriangle(int a, int b, int c) { }
    }
    public class Image : MaskableGraphic
    {
        public Sprite sprite;
        public Type type;
        public bool preserveAspect, fillCenter;
        public float fillAmount, pixelsPerUnitMultiplier;
        public enum Type { Simple, Sliced, Tiled, Filled }
    }
    public class RawImage : MaskableGraphic { public Texture texture; }
    public class Text : MaskableGraphic
    {
        public string text;
        public Font font;
        public int fontSize;
        public FontStyle fontStyle;
        public TextAnchor alignment;
        public HorizontalWrapMode horizontalOverflow;
        public VerticalWrapMode verticalOverflow;
        public bool resizeTextForBestFit;
        public float lineSpacing;
    }
    public class Selectable : UIBehaviour
    {
        public bool interactable;
        public Graphic targetGraphic;
        public Transition transition;
        public ColorBlock colors;
        public enum Transition { None, ColorTint, SpriteSwap, Animation }
        public Navigation navigation;
    }
    public struct Navigation { public Mode mode; public enum Mode { None, Automatic } public static Navigation defaultNavigation; }
    public struct ColorBlock
    {
        public Color normalColor, highlightedColor, pressedColor, selectedColor, disabledColor;
        public float colorMultiplier, fadeDuration;
        public static ColorBlock defaultColorBlock;
    }
    public class Button : Selectable { public ButtonClickedEvent onClick; public class ButtonClickedEvent : UnityEvent { } }
    public class Slider : Selectable
    {
        public float minValue, maxValue, value;
        public bool wholeNumbers;
        public RectTransform fillRect, handleRect;
        public Direction direction;
        public SliderEvent onValueChanged;
        public void SetValueWithoutNotify(float v) { }
        public class SliderEvent : UnityEvent<float> { }
        public enum Direction { LeftToRight, RightToLeft }
    }
    public class CanvasScaler : UIBehaviour
    {
        public ScaleMode uiScaleMode;
        public Vector2 referenceResolution;
        public float matchWidthOrHeight;
        public ScreenMatchMode screenMatchMode;
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
    }
    public class GraphicRaycaster : UIBehaviour { }
    public class LayoutElement : UIBehaviour { public float minHeight, preferredHeight, flexibleWidth, preferredWidth, minWidth, flexibleHeight; }
    public class HorizontalLayoutGroup : UIBehaviour { public float spacing; public RectOffset padding; public bool childForceExpandWidth, childForceExpandHeight, childControlWidth, childControlHeight; public TextAnchor childAlignment; }
    public class Outline : UIBehaviour { public Color effectColor; public Vector2 effectDistance; }
}

namespace UnityEngine
{
    public class RectOffset { public RectOffset(int l, int r, int t, int b) { } }
}

namespace UnityEditor
{
    using UnityEngine;
    public class InitializeOnLoadAttribute : Attribute { }
    public class MenuItem : Attribute { public MenuItem(string s) { } public MenuItem(string s, bool v, int p) { } }
    public static class EditorApplication
    {
        public delegate void CallbackFunction();
        public static CallbackFunction delayCall;
        public static CallbackFunction update;
        public static bool isPlaying, isPaused, isCompiling, isUpdating, isPlayingOrWillChangePlaymode;
        public static void QueuePlayerLoopUpdate() { }
        public static void Step() { }
        public static double timeSinceStartup;
        public static void EnterPlaymode() { }
        public static bool ExecuteMenuItem(string p) { return true; }
    }
    public static class AssetDatabase
    {
        public static bool IsValidFolder(string p) { return false; }
        public static string CreateFolder(string a, string b) { return ""; }
        public static void SaveAssets() { }
        public static void Refresh() { }
        public static string GUIDToAssetPath(string g) { return ""; }
        public static T LoadAssetAtPath<T>(string p) where T : Object { return null; }
        public static Object[] LoadAllAssetsAtPath(string p) { return null; }
        public static bool DeleteAsset(string p) { return true; }
    }
    public class EditorBuildSettingsScene { public EditorBuildSettingsScene(string p, bool e) { } public string path; public bool enabled; }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes; }
    public static class EditorUtility
    {
        public static bool DisplayDialog(string a, string b, string c) { return true; }
        public static bool DisplayDialog(string a, string b, string c, string d) { return true; }
        public static void SetDirty(Object o) { }
    }
    public static class EditorPrefs { public static bool GetBool(string k, bool d) { return d; } public static void SetBool(string k, bool v) { } }
    public static class SessionState { public static bool GetBool(string k, bool d) { return d; } public static void SetBool(string k, bool v) { } public static string GetString(string k, string d) { return d; } public static void SetString(string k, string v) { } }
    public static class PlayerSettings
    {
        public static string productName, companyName;
        public static UIOrientation defaultInterfaceOrientation;
        public static bool allowedAutorotateToPortrait, allowedAutorotateToPortraitUpsideDown, allowedAutorotateToLandscapeLeft, allowedAutorotateToLandscapeRight, runInBackground;
    }
    public enum UIOrientation { Portrait, PortraitUpsideDown, LandscapeRight, LandscapeLeft, AutoRotation }
    public class SerializedObject { public SerializedObject(Object o) { } public SerializedProperty FindProperty(string n) { return null; } public bool ApplyModifiedProperties() { return true; } public bool ApplyModifiedPropertiesWithoutUndo() { return true; } }
    public class SerializedProperty { public int intValue; public string stringValue; }
    public static class Undo { public static void RegisterCreatedObjectUndo(Object o, string n) { } }
    public static class Selection { public static Object activeObject; }
}

namespace UnityEditor.SceneManagement
{
    using UnityEngine.SceneManagement;
    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }
    public enum OpenSceneMode { Single, Additive }
    public static class EditorSceneManager
    {
        public static Scene NewScene(NewSceneSetup s, NewSceneMode m) { return new Scene(); }
        public static Scene OpenScene(string p, OpenSceneMode m) { return new Scene(); }
        public static Scene OpenScene(string p) { return new Scene(); }
        public static Scene GetActiveScene() { return new Scene(); }
        public static bool SaveScene(Scene s, string p) { return true; }
        public static bool SaveCurrentModifiedScenesIfUserWantsTo() { return true; }
        public static void MarkSceneDirty(Scene s) { }
    }
}

namespace UnityEngine
{
    public static class PlayerPrefs
    {
        public static int GetInt(string k, int d) { return d; }
        public static string GetString(string k, string d) { return d; }
        public static void SetString(string k, string v) { }
        public static void SetInt(string k, int v) { }
        public static void DeleteKey(string k) { }
        public static void Save() { }
    }
    public static class ScreenCapture { public static void CaptureScreenshot(string path) { } }
    public enum LogType { Error, Assert, Warning, Log, Exception }
    public delegate void LogCallback(string condition, string stackTrace, LogType type);
}

namespace UnityEditor.Compilation
{
    public enum CompilerMessageType { Error, Warning, Info }
    public struct CompilerMessage { public string message, file; public int line, column; public CompilerMessageType type; }
    public static class CompilationPipeline
    {
        public static event System.Action<object> compilationStarted;
        public static event System.Action<object> compilationFinished;
        public static event System.Action<string, CompilerMessage[]> assemblyCompilationFinished;
    }
}

namespace UnityEditorInternal
{
    public static class InternalEditorUtility { public static bool isApplicationActive; }
}
