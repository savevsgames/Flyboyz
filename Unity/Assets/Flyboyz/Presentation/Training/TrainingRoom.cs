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
