using Flyboyz.Presentation.Targeting;
using UnityEngine;
using UnityEngine.Rendering;
using NVector3 = System.Numerics.Vector3;

namespace Flyboyz.Presentation.FlightCamera.Preview
{
    /// <summary>
    /// Editor-only stand-in for the movement controller. Add it to an empty object in a disposable scene and
    /// press Play. It builds the course, the creatures and a camera, then loops the stations.
    /// Disable it, or delete its object, before the runtime takes ownership of PlayerRoot.
    /// </summary>
    public sealed class FlightCameraPreview : MonoBehaviour
    {
        [SerializeField, Range(0, 9), Tooltip("Station to play first.")]
        private int station;

        [SerializeField, Tooltip("Repeat one station instead of playing them all.")]
        private bool repeatStation;

        public int Station => station;
        public float StationTime => time;
        public Transform Pivot => pivot;
        public FlightCameraRig Rig => rig;

        private GameObject world;
        private Transform level;
        private Transform root;
        private Transform pivot;
        private readonly Transform[] creatures = new Transform[3];
        private TargetMarker marker;
        private FlightCameraRig rig;
        private float time;

        private void OnEnable()
        {
            world = new GameObject("FlightCameraPreviewWorld");

            root = new GameObject("PlayerRoot").transform;
            root.SetParent(world.transform, false);
            var presentation = new GameObject("PresentationRoot").transform;
            presentation.SetParent(root, false);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(presentation, false);
            Shape(PrimitiveType.Cube, "Body", visual, NVector3.Zero, new NVector3(0.45f, 0.4f, 1f));
            Shape(PrimitiveType.Sphere, "Head", visual, new NVector3(0f, 0.1f, 0.5f), new NVector3(0.4f, 0.4f, 0.4f));
            pivot = new GameObject("CameraTarget").transform;
            pivot.SetParent(presentation, false);

            for (int i = 0; i < creatures.Length; i++)
            {
                creatures[i] = Shape(PrimitiveType.Sphere, "Creature " + i, world.transform, NVector3.Zero, NVector3.One).transform;
                Destroy(creatures[i].GetComponent<Collider>());
            }

            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.SetParent(world.transform, false);
            light.transform.rotation = Quaternion.Euler(50f, 30f, 0f);

            var cameraObject = new GameObject("FlightCamera");
            cameraObject.transform.SetParent(world.transform, false);
            var view = cameraObject.AddComponent<Camera>();
            view.nearClipPlane = 0.1f;
            view.depth = 100f;
            rig = cameraObject.AddComponent<FlightCameraRig>();
            marker = cameraObject.AddComponent<TargetMarker>();

            Begin(station);
        }

        private void OnDisable()
        {
            if (world != null)
            {
                Destroy(world);
            }
        }

        private void Update()
        {
            // Matches the rig's unscaled clock.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            time += dt;
            CourseStation current = FlightCameraCourse.Stations[station];
            if (time > current.Duration)
            {
                int next = repeatStation ? station : (station + 1) % FlightCameraCourse.Stations.Count;
                Begin(next);
                return;
            }

            CourseSample sample = current.Sample(time);
            Move(sample);
            rig.AddLook(new Vector2(sample.LookRate.X, sample.LookRate.Y) * dt);
        }

        private void Begin(int index)
        {
            station = index;
            time = 0f;
            if (level != null)
            {
                level.gameObject.SetActive(false);
                Destroy(level.gameObject);
            }

            CourseStation current = FlightCameraCourse.Stations[index];
            level = new GameObject("Station " + current.Name).transform;
            level.SetParent(world.transform, false);
            foreach (CourseBox box in current.Boxes)
            {
                GameObject shape = Shape(PrimitiveType.Cube, "Wall", level, box.Center, box.Size);
                shape.transform.rotation = Quaternion.Euler(0f, box.Yaw, 0f);
                shape.layer = LayerMask.NameToLayer("World");
            }

            Move(current.Sample(0f));
            Physics.SyncTransforms();
            rig.Follow(root, pivot, 0f);
            Debug.Log("Flight camera preview: " + current.Name);
        }

        private void Move(CourseSample sample)
        {
            root.position = ToUnity(sample.Pivot);
            int count = sample.Creatures?.Length ?? 0;
            for (int i = 0; i < creatures.Length; i++)
            {
                creatures[i].gameObject.SetActive(i < count);
                if (i < count)
                {
                    creatures[i].position = ToUnity(sample.Creatures[i]);
                }
            }

            Transform locked = count > 0 && sample.Locked >= 0 ? creatures[sample.Locked] : null;
            rig.TrackTarget = locked;
            marker.SetLocked(locked);
            marker.SetCandidate(count > 0 && sample.Candidate >= 0 ? creatures[sample.Candidate] : null);
        }

        private static GameObject Shape(PrimitiveType type, string name, Transform parent, NVector3 position, NVector3 size)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = ToUnity(position);
            shape.transform.localScale = ToUnity(size);

            // Primitives ship with a built-in pipeline material. Use the active pipeline's own when there is one.
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null && pipeline.defaultMaterial != null)
            {
                shape.GetComponent<Renderer>().sharedMaterial = pipeline.defaultMaterial;
            }

            return shape;
        }

        private static Vector3 ToUnity(NVector3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
