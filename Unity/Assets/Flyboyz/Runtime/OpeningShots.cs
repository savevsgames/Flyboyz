using UnityEngine;

namespace Flyboyz.Runtime
{
    // Late enough to frame the actors after the gameplay camera, even while dialogue stops time.
    [DefaultExecutionOrder(1200)]
    public sealed class OpeningShots : MonoBehaviour
    {
        private const float Duration = 2;
        private Transform general, dad, child, door, pod;
        private Renderer[] pilot;
        private float elapsed;
        public bool Sealing { get; private set; }
        public bool Briefing { get; set; }

        private bool waking;

        // The kid as pod 05 opens. The player already waits at staging, so a stand-in sits in the pod.
        public bool Waking
        {
            get => waking;
            set
            {
                value &= !Sealing;
                if (waking == value) return;
                waking = value;
                if (child) child.gameObject.SetActive(value);
                if (value) child.SetPositionAndRotation(pod.position, Quaternion.identity);
            }
        }

        public bool Frozen { get; set; }

        public void Bind(Transform player, Transform kid, Transform briefing, Transform chamber)
        {
            child = kid;
            pod = chamber;
            pilot = player.Find("PresentationRoot").GetComponentsInChildren<Renderer>(true);
            general = Instantiate(child, briefing.parent);
            general.name = "General Fliesenhover";
            general.localScale *= 1.5f;
            general.SetPositionAndRotation(briefing.position + new Vector3(0,1,1.9f), Quaternion.Euler(0,180,0));
            Trim(general, "Cap", new Vector3(0,.58f,0), new Vector3(.86f,.16f,.73f), Color.black);
            Trim(general, "Peak", new Vector3(0,.51f,.38f), new Vector3(.74f,.05f,.36f), Color.yellow);
            for (int side = -1; side <= 1; side += 2)
                Trim(general, "Moustache", new Vector3(.14f * side,.12f,.4f),
                    new Vector3(.33f,.09f,.09f), Color.white).localRotation = Quaternion.Euler(0,0,-side*16);
            dad = Instantiate(child, chamber.parent);
            // The intact room disappears at seal. Keep Dad and the rim independent of that root.
            dad.SetParent(null, true);
            dad.localScale *= 1f/.72f;
            dad.name = "Commander at pod 05";
            door = Trim(dad,"Locking bar",Vector3.zero,new Vector3(2.2f,.13f,.16f),Color.cyan);
            door.SetParent(null, false);
            dad.gameObject.SetActive(false);
            door.gameObject.SetActive(false);
        }

        private static Transform Trim(Transform parent, string label, Vector3 at, Vector3 size, Color color)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = label;
            part.GetComponent<Collider>().enabled = false;
            part.transform.SetParent(parent,false);
            part.transform.localPosition = at;
            part.transform.localScale = size;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor",color);
            part.GetComponent<Renderer>().SetPropertyBlock(block);
            return part.transform;
        }

        public void Seal()
        {
            elapsed = 0;
            Sealing = true;
            child.gameObject.SetActive(true);
            dad.gameObject.SetActive(true);
            door.gameObject.SetActive(true);
            foreach (var part in pilot) if (part) part.forceRenderingOff = true;
        }

        public void Finish()
        {
            if (!Sealing) return;
            Sealing = false;
            if (dad) dad.gameObject.SetActive(false);
            if (door) door.gameObject.SetActive(false);
            if (child) child.gameObject.SetActive(false);
            foreach (var part in pilot) if (part) part.forceRenderingOff = false;
        }

        private void OnDisable()
        {
            Waking = false;
            Finish();
        }

        private void OnDestroy()
        {
            if (dad) Destroy(dad.gameObject);
            if (door) Destroy(door.gameObject);
            if (general) Destroy(general.gameObject);
        }

        private void LateUpdate()
        {
            if (Sealing && !Frozen) elapsed += Time.unscaledDeltaTime;
            if (Sealing && elapsed >= Duration) Finish();
            if (!Sealing && !Briefing && !Waking) return;
            var cam = Camera.main;
            if (!cam) return;
            Vector3 eye, focus;
            if (Sealing)
            {
                Vector3 p = pod.position;
                float close = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1.45f,elapsed));
                child.SetPositionAndRotation(p + Vector3.forward * Mathf.SmoothStep(1.55f,0,elapsed/.55f),
                    Quaternion.Euler(0,-15,0));
                dad.SetPositionAndRotation(p + new Vector3(-1.15f,0,2.28f),Quaternion.Euler(0,150,0));
                door.position = p + new Vector3(0,Mathf.Lerp(1.1f,-1.95f,close),1.55f);
                eye = p + new Vector3(2.45f,.62f,4.65f);
                focus = p + new Vector3(-.35f,-.12f,1.12f);
            }
            else if (Waking)
            {
                // docs/World/EscapeRing.md: five units out from his face.
                focus = pod.position;
                eye = focus + Vector3.forward * 5;
            }
            else
            {
                focus = general.position + Vector3.up*.17f;
                eye = focus + new Vector3(1.45f,.34f,-2.45f);
            }
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        }

        // A tinted pane fills down to the moving rim. No shader or external texture dependency.
        public void DrawGlass()
        {
            var cam = Camera.main;
            if (!cam || !Sealing || Event.current.type != EventType.Repaint) return;
            Vector3 top = pod.position + new Vector3(0,1.1f,1.55f);
            for (int i = 0; i < 64; i++)
            {
                Vector3 dx = Vector3.right * (i / 64f - .5f) * 2.2f;
                Vector3 a = cam.WorldToScreenPoint(top + dx);
                Vector3 b = cam.WorldToScreenPoint(door.position + dx);
                Vector3 c = cam.WorldToScreenPoint(top + dx + Vector3.right * (2.2f / 64));
                GUI.color = new Color(.2f,.82f,1,i == 8 || i == 9 ? .52f : .17f);
                GUI.DrawTexture(new Rect(a.x,Screen.height-a.y,Mathf.Abs(c.x-a.x)+.5f,Mathf.Max(0,a.y-b.y)),Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }
    }
}
