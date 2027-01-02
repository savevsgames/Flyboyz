using System;
using Flyboyz.Core;
using UnityEngine;

namespace Flyboyz.Runtime
{
    // Run after FlightCameraRig. No lens, pilot, shared material or flood state changes.
    [DefaultExecutionOrder(1100)]
    public sealed class BreachView : MonoBehaviour
    {
#pragma warning disable 0649
        [Serializable] private class Piece
        {
            public string room, key;
            public float[] centre, size, target;
        }
        [Serializable] private class Survey
        {
            public Piece[] cracks, water, lights;
            public Piece view;
        }
#pragma warning restore 0649
        private BreachBeat beat;
        private Transform[] streams;
        private Survey survey;
        private GameObject effects;
        private Light alarm;
        private float amplitude;
        private static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

        public void Bind(Transform intact, TextAsset data, BreachBeat timing, float shake)
        {
            beat = timing;
            amplitude = shake;
            survey = JsonUtility.FromJson<Survey>(data.text);
            effects = new GameObject("First breach");
            effects.transform.SetParent(intact,false);
            foreach (var split in survey.cracks) Sheet(split, Color.black);
            streams = new Transform[survey.water.Length];
            for (int i = 0; i < streams.Length; i++)
                streams[i] = Sheet(survey.water[i], new Color(.02f,.42f,1f));
            foreach (var lamp in survey.lights)
            foreach (var room in intact.GetComponentsInChildren<Transform>(true))
            {
                if (room.name != lamp.room) continue;
                var source = room.Find(lamp.key);
                if (!source) throw new InvalidOperationException(lamp.key);
                // Overlay the fixture only while the alarm is active.
                var overlay = Sheet(lamp, Color.red);
                overlay.localScale = source.lossyScale * 1.03f;
            }
            alarm = new GameObject("Lab warning").AddComponent<Light>();
            alarm.transform.SetParent(effects.transform,false);
            alarm.transform.position = V(survey.view.target) + Vector3.up;
            alarm.color = Color.red;
            alarm.range = 18;
            effects.SetActive(false);
        }

        private Transform Sheet(Piece part, Color tint)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = part.key;
            go.GetComponent<Collider>().enabled = false;
            go.transform.SetParent(effects.transform,false);
            go.transform.position = V(part.centre);
            if (part.size != null && part.size.Length == 3) go.transform.localScale = V(part.size);
            var paint = new MaterialPropertyBlock();
            paint.SetColor("_BaseColor",tint);
            paint.SetColor("_Color",tint);
            go.GetComponent<Renderer>().SetPropertyBlock(paint);
            return go.transform;
        }

        private void LateUpdate()
        {
            if (!effects) return;
            float t = beat.Fraction;
            effects.SetActive(t > 0);
            if (!effects.activeInHierarchy) return;
            alarm.intensity = 30 + 65 * Mathf.Pow(1-t,2);
            for (int i = 0; i < streams.Length; i++)
            {
                var data = survey.water[i];
                var size = V(data.size);
                float drop = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,1,t));
                streams[i].position = V(data.centre) + Vector3.up * (size.y * (1-drop) * .5f);
                streams[i].localScale = new Vector3(size.x,size.y * drop,size.z);
            }
            if (!beat.Playing || !Camera.main) return;
            Vector3 offset = new Vector3(Mathf.Sin(t*53), Mathf.Sin(t*71),0) * (amplitude * (1-t));
            Vector3 eye = V(survey.view.centre);
            Camera.main.transform.SetPositionAndRotation(eye + offset, Quaternion.LookRotation(V(survey.view.target)-eye));
        }
    }
}
