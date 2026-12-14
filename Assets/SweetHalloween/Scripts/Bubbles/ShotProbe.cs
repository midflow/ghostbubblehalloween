#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace GhostBubble.Campaign
{
    // Predict in a separate physics world. Copy shapes, never gameplay scripts or their events.
    public sealed class ShotProbe : MonoBehaviour
    {
        readonly Dictionary<GameObject,int> ids = new();
        int hit = -2;
        Vector2 contact;
        int banks;
        void OnTriggerEnter2D(Collider2D other) => Touch(other);
        void OnCollisionEnter2D(Collision2D collision) => Touch(collision.collider);
        void Touch(Collider2D other)
        {
            if (hit != -2) return;
            if (!ids.TryGetValue(other.gameObject, out int index)) { banks++; return; }
            hit = index;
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
            var scene = SceneManager.CreateScene("Shot prediction",new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            try
            {
                var physics = scene.GetPhysicsScene2D();
                var projectile = Copy(scene,loaded);
                var probe = projectile.AddComponent<ShotProbe>();
                var body = projectile.AddComponent<Rigidbody2D>();
                body.gravityScale = 0;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                body.linearVelocity = (aim-body.position).normalized * 15f;
                var board = game.creatorBall.Board;
                var cells = game.creatorBall.squares;
                for (int i=0;i<board.Model.Count;i++)
                {
                    if (board.Model[i]==0) continue;
                    var obj = cells[i].GetComponent<Grid>().Busy;
                    probe.ids.Add(Copy(scene,obj),i);
                }
                probe.ids.Add(Copy(scene,game.TopBorder),-1);
                foreach (var wall in Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None))
                    if (wall.gameObject.scene == game.gameObject.scene && wall.gameObject.layer == LayerMask.NameToLayer("Border")
                        && !wall.isTrigger && wall.gameObject != game.TopBorder)
                        Copy(scene,wall.gameObject);
                Physics2D.SyncTransforms();
                for (int i=0;i<Mathf.CeilToInt(8f/Time.fixedDeltaTime) && probe.hit==-2;i++)
                {
                    body.linearVelocity = body.linearVelocity.normalized*15f;
                    if (!physics.Simulate(Time.fixedDeltaTime)) throw new System.InvalidOperationException("Physics probe unavailable");
                }
                int cell = probe.hit==-2 ? -1 : board.Nearest(probe.contact,probe.hit);
                Debug.Log($"PROBE hit={probe.hit} impact={probe.contact:F4} cell={cell} banks={probe.banks}");
                return (cell,probe.banks);
            }
            finally { SceneManager.UnloadSceneAsync(scene); }
        }
    }
}
#endif
