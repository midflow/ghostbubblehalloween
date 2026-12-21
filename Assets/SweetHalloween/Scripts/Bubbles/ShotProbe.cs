#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace GhostBubble.Campaign
{
    // Sample the simulation clock in Play Mode, not EditorApplication.update wall time.
    public sealed class CadenceRecorder : MonoBehaviour
    {
        void Update()
        {
            Debug.Log($"PACING frame={Time.frameCount} actual={Time.deltaTime:R}");
        }
    }

    // Predict in a separate physics world. Copy shapes, never gameplay scripts or their events.
    public sealed class ShotProbe : MonoBehaviour
    {
        // UnloadSceneAsync can leave the previous world registered until a later frame.
        static long nextWorld;
        Dictionary<GameObject,int> ids;
        int hit = -2;
        Vector2 contact;
        int specialHit = -1;
        int banks, specialBanks;
        int banksBeforeStep;
        void OnTriggerEnter2D(Collider2D other)
        {
            // The projectile trigger can overlap a wall before the solid circle
            // reflects. Runtime only counts OnCollisionEnter2D for a bank.
            if (ids.ContainsKey(other.gameObject)) Touch(other);
        }
        void OnCollisionEnter2D(Collision2D collision) => Touch(collision.collider);
        void Touch(Collider2D other)
        {
            if (!ids.TryGetValue(other.gameObject, out int index))
            {
                // Normal shots stop immediately. Specials collect
                // contacts in the final physics step until FlushSpecialContact.
                specialBanks++;
                if (hit == -2) banks++;
                return;
            }
            specialHit = SpecialEngine.Contact(specialHit,index);
            if (hit != -2) return;
            hit = index;
            // Normal rail attachment wins ties with a wall in the same step.
            if (index == -1) banks = banksBeforeStep;
            contact = transform.position;
        }

        static GameObject Copy(Scene scene,GameObject source)
        {
            var go = new GameObject("Probe shape");
            SceneManager.MoveGameObjectToScene(go,scene);
            go.layer = source.layer;
            go.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
            go.transform.localScale = source.transform.lossyScale;
            foreach (var input in source.GetComponents<Collider2D>())
            {
                if (!input.enabled && !(input is CircleCollider2D && source.GetComponent<Rigidbody2D>())) continue;
                Collider2D output;
                if (input is BoxCollider2D box)
                {
                    var copy = go.AddComponent<BoxCollider2D>();
                    copy.size = box.size;
                    copy.edgeRadius = box.edgeRadius;
                    output = copy;
                }
                else if (input is CircleCollider2D circle)
                {
                    var copy = go.AddComponent<CircleCollider2D>();
                    copy.radius = circle.radius;
                    output = copy;
                }
                else continue;
                output.offset = input.offset;
                output.isTrigger = input.isTrigger;
                output.sharedMaterial = input.sharedMaterial;
            }
            return go;
        }

        public static (int cell,int banks) Predict(mainscript game,GameObject loaded,Vector2 aim)
        {
            var prediction = Scan(game,loaded,new[]{aim})[0];
            return (prediction.cell,prediction.banks);
        }

        public static List<(int cell,int banks,int hit,int specialBanks)> Scan(mainscript game,GameObject loaded,IEnumerable<Vector2> aims)
        {
            var results = new List<(int,int,int,int)>();
            var scene = SceneManager.CreateScene($"Shot prediction {++nextWorld}",new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            try
            {
                var physics = scene.GetPhysicsScene2D();
                var ids = new Dictionary<GameObject,int>();
                var board = game.creatorBall.Board;
                var cells = game.creatorBall.squares;
                for (int i=0;i<board.Model.Count;i++)
                {
                    if (board.Model[i]==0) continue;
                    var obj = cells[i].GetComponent<Grid>().Busy;
                    ids.Add(Copy(scene,obj),i);
                }
                // Only Vertical attaches at the ceiling. Orbit can bank off it
                // and reach a bubble even in the very same physics step.
                var ceiling = Copy(scene,game.TopBorder);
                if (LevelData.mode == ModeGame.Vertical) ids.Add(ceiling,-1);
                foreach (var wall in Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None))
                    if (wall.gameObject.scene == game.gameObject.scene && wall.gameObject.layer == LayerMask.NameToLayer("Border")
                        && !wall.isTrigger && wall.gameObject != game.TopBorder)
                        Copy(scene,wall.gameObject);
                foreach (var aim in aims)
                {
                    // New body per ray prevents contacts or transform interpolation from leaking across aims.
                    var projectile = Copy(scene,loaded);
                    var probe = projectile.AddComponent<ShotProbe>();
                    var body = projectile.AddComponent<Rigidbody2D>();
                    body.gravityScale = 0;
                    body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                    Vector2 origin = body.position;
                    probe.ids = ids;
                    body.linearVelocity = (aim-origin).normalized * 15f;
                    Physics2D.SyncTransforms();
                    for (int i=0;i<Mathf.CeilToInt(8f/Time.fixedDeltaTime) && probe.hit==-2;i++)
                    {
                        body.linearVelocity = body.linearVelocity.normalized*15f;
                        probe.banksBeforeStep = probe.banks;
                        if (!physics.Simulate(Time.fixedDeltaTime)) throw new System.InvalidOperationException("Physics probe unavailable");
                    }
                    int cell = probe.hit==-2 ? -1 : board.Nearest(probe.contact,probe.hit);
                    projectile.SetActive(false);
                    results.Add((cell,probe.banks,probe.specialHit,probe.specialBanks));
                }
                return results;
            }
            finally { SceneManager.UnloadSceneAsync(scene); }
        }
    }
}
#endif
