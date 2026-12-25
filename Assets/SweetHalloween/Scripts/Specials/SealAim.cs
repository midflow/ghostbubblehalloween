using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace GhostBubble
{
    // UI units / 100. Isolated from campaign colliders and Time.fixedDeltaTime.
    public sealed class SealAim : System.IDisposable
    {
        readonly Scene scene;
        readonly PhysicsScene2D world;
        readonly Dictionary<Collider2D,int> targets=new();
        readonly RaycastHit2D[] hits=new RaycastHit2D[32];
        readonly List<GameObject> pieces=new();
        static int serial;
        public SealAim()
        {
            scene=SceneManager.CreateScene("Seal "+(++serial),new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            world=scene.GetPhysicsScene2D();
        }
        public void Dispose()
        {
            if(scene.IsValid()) SceneManager.UnloadSceneAsync(scene);
        }
        public void Set(SealPuzzle.State s)
        {
            targets.Clear();
            foreach(var obj in pieces) obj.SetActive(false);
            void Add(int x,int y,int radius,int id)
            {
                int index=targets.Count;
                if(index==pieces.Count)
                {
                    var obj=new GameObject("Seal");
                    SceneManager.MoveGameObjectToScene(obj,scene);
                    obj.AddComponent<CircleCollider2D>();
                    pieces.Add(obj);
                }
                var item=pieces[index];
                item.transform.position=new Vector2(x,y)*.01f;
                var shape=item.GetComponent<CircleCollider2D>();
                shape.radius=radius*.01f;
                item.SetActive(true);
                targets.Add(shape,id);
            }
            for(int side=-1;side<=1;side+=2)
                Add(SealPuzzle.PostX(side),SealPuzzle.PostY,SealPuzzle.Stone,-1);
            for(int i=0;i<4;i++)
                for(int k=1;k<=s.Left(i);k++)
                    Add(SealPuzzle.X(i),SealPuzzle.Y(k),SealPuzzle.Target,k==s.Left(i)?i:-1);
            Physics2D.SyncTransforms();
        }
        public struct Path
        {
            public int Hit;
            public bool Bank;
            public Vector2 Corner,Stop;
            public float Length => Corner.magnitude+(Stop-Corner).magnitude;
            public Vector2 At(float t)
            {
                float d=Length*t;
                return d<Corner.magnitude ? Corner.normalized*d :
                    Corner+(Stop-Corner).normalized*(d-Corner.magnitude);
            }
        }
        public Path Trace(float degrees)
        {
            float a=Mathf.Clamp(degrees,-65,65)*Mathf.Deg2Rad;
            Vector2 dir=new(Mathf.Sin(a),Mathf.Cos(a)), start=Vector2.zero;
            Path path=new(){Hit=-1};
            for(int pass=0;pass<2;pass++)
            {
                float wall=(SealPuzzle.Wall-Mathf.Sign(dir.x)*start.x)/Mathf.Max(.00001f,Mathf.Abs(dir.x));
                float top=(740-start.y)/dir.y;
                float length=Mathf.Min(wall,top);
                int count=world.CircleCast(start*.01f,SealPuzzle.Ball*.01f,dir,length*.01f,ContactFilter2D.noFilter,hits);
                if(count>0)
                {
                    path.Hit=targets[hits[0].collider];
                    path.Stop=hits[0].centroid*100f;
                    break;
                }
                path.Stop=start+dir*length;
                if(top<=wall || pass==1) break;
                path.Bank=true;
                path.Corner=start=path.Stop;
                dir.x=-dir.x;
            }
            return path;
        }
    }
}
