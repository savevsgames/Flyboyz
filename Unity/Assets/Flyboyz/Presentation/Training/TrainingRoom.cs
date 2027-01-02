using Flyboyz.Presentation.Flight;
using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Training
{
    /// <summary>
    /// Puts the sparring partners at their places. Once the player reaches the room, R brings him back to its
    /// entrance instead of the surface, which also gives the partners their health back.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainingRoom : MonoBehaviour
    {
        [SerializeField] private FlightController player;
        [SerializeField] private FlightInputDriver driver;
        [SerializeField, Tooltip("He has arrived when he is past this, along its forward.")] private Transform entry;
        [SerializeField, Tooltip("One partner for each, facing its forward.")] private Transform[] spots;
        [SerializeField] private GameObject partner;

        public PracticeEnemy[] Partners { get; private set; }

        /// <summary>True from the first time he reaches the room.</summary>
        public bool Entered { get; private set; }

        public void Connect(FlightController flight, FlightInputDriver input, Transform entrance, Transform[] places,
            GameObject prefab)
        {
            player = flight;
            driver = input;
            entry = entrance;
            spots = places;
            partner = prefab;
        }

        private void Awake()
        {
            Partners = new PracticeEnemy[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                GameObject made = Instantiate(partner, spots[i].position, spots[i].rotation);
                made.name = "Partner" + (i + 1);
                if (!made.TryGetComponent(out PracticeEnemy enemy))
                {
                    enemy = made.AddComponent<PracticeEnemy>();
                }

                Partners[i] = enemy;
            }
        }

        private void Start()
        {
            // After every OnEnable, so the partners' visuals already listen for the first reset.
            for (int i = 0; i < spots.Length; i++)
            {
                Partners[i].Configure(player, spots[i].position);
            }

            // Without the room's size they stand at their places and never circle or take turns.
            if (player.TryGetComponent(out SparringDefense defense))
            {
                Collider floor = Box("arena.floor"), ceiling = Box("arena.ceiling");
                if (floor == null || ceiling == null)
                {
                    Debug.LogError("TrainingRoom found no arena.floor or arena.ceiling, so the partners stand still.", this);
                    return;
                }

                Bounds inside = floor.bounds;
                inside.SetMinMax(
                    new Vector3(inside.min.x, inside.max.y, inside.min.z),
                    new Vector3(inside.max.x, ceiling.bounds.min.y, inside.max.z));
                defense.SetArena(inside);
                player.gameObject.AddComponent<PracticeMenu>().Bind(inside, entry.position, Partners);
            }
        }

        /// <summary>A collider of the generated room, at any depth.</summary>
        private Collider Box(string box)
        {
            foreach (Collider found in entry.root.GetComponentsInChildren<Collider>())
            {
                if (found.name == box)
                {
                    return found;
                }
            }

            return null;
        }

        private void Update()
        {
            if (!Entered && entry.InverseTransformPoint(player.transform.position).z > 0f)
            {
                Entered = true;
                driver.SetStart(entry.position);
            }
        }
    }
}
