using Flyboyz.Core;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // The feet are the reference frame. Keep the lock at the winding band until the walker falls.
    public sealed class PracticeWalker : MonoBehaviour
    {
        private const int Segments = 24, MaxHealth = 10;
        private readonly LegWrap wrap = new LegWrap();
        private readonly Transform[] coils = new Transform[Segments * LegWrap.Laps];
        private readonly Transform[] legs = new Transform[2];
        private Transform body, mark;
        private FlightController pilot;
        private Vector3 origin;
        private FlyPaperLine line;
        private Targetable target;
        private double clock;
        private int health;
        public event System.Action Cleared;

        private Transform Part(string label, Vector3 scale, Color color)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.GetComponent<Collider>().enabled = false;
            obj.name = label;
            obj.transform.SetParent(transform,false);
            obj.transform.localScale = scale;
            var paint = new MaterialPropertyBlock();
            paint.SetColor("_BaseColor",color);
            paint.SetColor("_Color",color);
            obj.GetComponent<Renderer>().SetPropertyBlock(paint);
            return obj.transform;
        }

        public void Begin(FlightController owner, Bounds room)
        {
            pilot = owner;
            origin = new Vector3(room.center.x,room.min.y+.1f,room.center.z);
            body = Part("Stiltz", new Vector3(3.8f,.8f,1),new Color(.36f,.2f,.08f));
            for (int i = 0; i < 2; i++)
            {
                legs[i] = Part("Leg", new Vector3(.31f,8,.34f),new Color(.6f,.38f,.12f));
                var band = Part("Knee",Vector3.one,Color.yellow);
                band.SetParent(legs[i],false);
                band.localScale = new Vector3(1.4f,.035f,1.4f);
                var eye = Part("Eye",Vector3.one,Color.red);
                eye.SetParent(body,false);
                eye.localScale = new Vector3(.08f,.4f,.25f);
                eye.localPosition = new Vector3((i==0?1:-1)*.12f,.1f,-.48f);
            }
            for (int i = 0; i < coils.Length; i++)
            {
                float a = 2*Mathf.PI*i/Segments;
                var strip = Part("Fly paper",new Vector3(.1f,.14f,.55f),Color.cyan);
                strip.localPosition = new Vector3(1.76f*Mathf.Cos(a),1.4f+i*.018f,1.76f*Mathf.Sin(a));
                strip.localRotation = Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
                coils[i] = strip;
            }
            mark = new GameObject("Wrap point").transform;
            mark.SetParent(transform,false);
            target = mark.gameObject.AddComponent<Targetable>();
            target.Impact += Hit;
            pilot.PoseReset += Restart;
            Restart();
        }

        public void Attach(FlyPaperLine next)
        {
            Release();
            line = next;
        }

        private void Release()
        {
            if (line && !line.Loaded) line.Release();
            line = null;
        }

        private void Restart()
        {
            Release();
            wrap.Reset();
            transform.position = origin;
            clock = pilot.EnemyTime;
            fall = 0;
            health = MaxHealth;
            target.enabled = true;
            Pose(0,0);
        }

        private void Hit(StrikeKind kind, Vector3 direction, int bonus, float distance)
        {
            if (!wrap.Fallen || health <= 0) return;
            health = Mathf.Max(0,health-wrap.Damage((kind == StrikeKind.Kick ? 2 : 1)+bonus,
                target.LastWeight));
            if (health == 0)
            {
                target.enabled = false;
                Cleared?.Invoke();
            }
        }

        private void Pose(float phase, float fall)
        {
            float height = Mathf.Lerp(8,1,fall);
            body.localPosition = Vector3.up*height;
            body.localRotation = Quaternion.Euler(0,0,fall*16);
            mark.localPosition = Vector3.up*Mathf.Lerp(2,height,fall);
            for (int i = 0; i < legs.Length; i++)
            {
                var leg = legs[i];
                float sign = i==0 ? -1 : 1;
                float swing = Mathf.Sin(phase)*sign*(1-fall);
                var foot = new Vector3(sign*LegWrap.LegOffset,Mathf.Max(0,swing)*.36f,swing*.55f);
                var hip = body.localPosition + Vector3.right * sign * LegWrap.LegOffset;
                foot.z += sign*fall*4;
                leg.localPosition = (hip+foot)*.5f;
                leg.localRotation = Quaternion.FromToRotation(Vector3.up,hip-foot);
                leg.localScale = new Vector3(.31f,(hip-foot).magnitude,.34f);
            }
            for (int i=0;i<coils.Length;i++)
                coils[i].gameObject.SetActive(i < wrap.Turns*Segments && fall < .8f);
        }

        private float fall;
        private void LateUpdate()
        {
            if (!pilot || !target || health <= 0) return;
            double now = pilot.EnemyTime;
            float dt = Mathf.Max(0,(float)(now-clock));
            clock = now;
            if (!wrap.Fallen && !line) transform.position = Vector3.MoveTowards(transform.position,
                origin + Vector3.right * (2*Mathf.Sin((float)now)),dt*2);
            Vector3 d = pilot.transform.position-transform.position;
            if (line && (line.Loaded || d.magnitude > WeaponRow.For(Weapon.Reel).Reach * 1.5f)) Release();
            bool attached = line && !line.Loaded;
            if (wrap.Step(now,new V(d.x,d.y,d.z),attached)) Release();
            fall = Mathf.MoveTowards(fall,wrap.Fallen?1:0,dt*3);
            Pose((float)now*4,fall);
        }

        private void OnDisable()
        {
            Release();
            if (pilot) pilot.PoseReset -= Restart;
        }

        private void OnGUI()
        {
            string text = health == 0 ? "Stiltz down!" : wrap.Fallen ? "Heavy damage ×2   •   "+health+" HP" :
                line && !line.Loaded ? $"Below knees   •   {wrap.Left} laps left   •   Click to let go" :
                "4   Reel    •    Click between the legs, then circle below the knees";
            GUI.Box(new Rect(Screen.width*.5f-250,Screen.height*.29f,500,32),text);
        }
    }
}
