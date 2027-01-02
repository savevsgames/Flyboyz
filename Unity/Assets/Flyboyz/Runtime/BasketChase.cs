using System;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // The scene owner forwards the existing Interact edge and renders the existing session dialogue.
    [DisallowMultipleComponent]
    public sealed class BasketChase : MonoBehaviour
    {
        private BasketMission mission;
        private Transform fly, basket;
        private const float Lift = 3.5f, DropSpeed = 18;
        public bool Complete => mission?.Step == BasketStep.Complete;
        public Vector3 Target => World(mission.Target);
        public string Objective => mission.Step switch
        {
            BasketStep.Spot => "Get within seven units of the fruit fly.",
            BasketStep.Chase => "Stay on its tail or cut it off before the last turn.",
            BasketStep.Hidden => "It hid! Leave the basket and close in on its last position.",
            BasketStep.Drop => "Get within six units and press E to drop the basket!",
            BasketStep.Caught => "Approach the basket and press E to question the fruit fly.",
            BasketStep.Questions => "Find out where the supplies are going.",
            _ => "The old club needs supplies. Find the next shipment."
        };

        private static Vector3 World(V p) => new Vector3(p.X, p.Y, p.Z);
        private static V Point(Vector3 p) => new V(p.x, p.y, p.z);

        public void Begin(MissionSession run, Vector3[] route = null)
        {
            mission = run.BeginBasket(route == null ? null : Array.ConvertAll(route, Point));
            if (!fly)
            {
                fly = Root("Fruit Fly");
                Part(fly, PrimitiveType.Sphere, Vector3.zero, new Vector3(.43f, .43f, .75f), new Color(1,.55f,.1f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Part(fly, PrimitiveType.Sphere, new Vector3(.15f * side,.1f,.24f), Vector3.one * .25f, Color.red);
                    Part(fly, PrimitiveType.Sphere, new Vector3(.29f * side,.19f,-.11f),
                        new Vector3(.56f,.06f,.42f), Color.white);
                }
                basket = Root("Berry Basket");
                var rim = new Color(.2f,.75f,.4f);
                for (int side = 0; side < 4; side++)
                {
                    Quaternion turn = Quaternion.Euler(0, 90 * side, 0);
                    for (int bar = -2; bar <= 2; bar++)
                        Part(basket, PrimitiveType.Cube, turn * new Vector3(bar * .44f, 0, 1.1f),
                            new Vector3(.08f, 1.5f, .08f), rim);
                    foreach (float y in new[] { -.7f, .7f })
                        Part(basket, PrimitiveType.Cube, turn * new Vector3(0,y,1.1f),
                            new Vector3(2.28f,.12f,.12f), rim).localRotation = turn;
                }
                for (int bar = -2; bar <= 2; bar++)
                    Part(basket, PrimitiveType.Cube, new Vector3(bar * .44f,.7f,0),
                        new Vector3(.08f,.08f,2.2f), rim);
            }
            Refresh();
        }

        public void Refresh()
        {
            fly.gameObject.SetActive(mission.Step != BasketStep.Hidden);
            fly.position = Target;
            basket.position = World(mission.Basket) + Vector3.up * (mission.Captured ? 0 : Lift);
        }

        public void Tick(bool interact)
        {
            if (mission == null || !isActiveAndEnabled) return;
            Vector3 before = Target;
            bool clear = !Physics.Linecast(transform.position, before, 1 << 6, QueryTriggerInteraction.Ignore);
            mission.Tick(Time.deltaTime, Point(transform.position), clear, interact);
            Vector3 delta = Target - before;
            if (delta.sqrMagnitude > .00001f) fly.rotation = Quaternion.LookRotation(delta);
            fly.gameObject.SetActive(mission.Step != BasketStep.Hidden);
            fly.position = Target;
            Vector3 goal = World(mission.Basket) + Vector3.up * (mission.Captured ? 0 : Lift);
            basket.position = Vector3.MoveTowards(basket.position, goal, DropSpeed * Time.deltaTime);
        }

        private Transform Root(string label)
        {
            var go = new GameObject(label);
            SceneManager.MoveGameObjectToScene(go, gameObject.scene);
            return go.transform;
        }

        private static Transform Part(Transform parent, PrimitiveType shape, Vector3 at, Vector3 size, Color tint)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.GetComponent<Collider>().enabled = false;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            var paint = new MaterialPropertyBlock();
            paint.SetColor("_BaseColor", tint);
            go.GetComponent<Renderer>().SetPropertyBlock(paint);
            return go.transform;
        }

        private void OnDisable()
        {
            if (fly) Destroy(fly.gameObject);
            if (basket) Destroy(basket.gameObject);
            fly = basket = null;
            mission = null;
        }
    }
}
