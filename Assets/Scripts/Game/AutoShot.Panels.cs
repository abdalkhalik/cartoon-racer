#if UNITY_STANDALONE || UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace CartoonRacer
{
    public partial class AutoShot
    {
        IEnumerator PanelAudit(GameDirector director,IEnumerable<int> stages)
        {
            int errors=0;
            foreach(int level in stages)
            {
                SelectLevelForShot(director,level);
                yield return null;
                director.StartRace();
                var car=director.PlayerCar;
                yield return null;
                var body=car.Visual.CraftedMachine;
                int i=System.Array.FindIndex(body.RendererSections,s=>s!=null && s.Name=="body" && !s.Glass);
                var filter=body.Renderers[i].GetComponent<MeshFilter>();
                var original=filter.sharedMesh;
                int vertices=original.vertexCount;
                uint indices=original.GetIndexCount(0);
                var velocity=car.Body.linearVelocity;
                car.Crumple(car.transform.forward,.1f);
                bool ok=filter.sharedMesh==original;
                car.Crumple(car.transform.forward,1);
                var panels=car.GetComponent<ImpactPanels>();
                int count=panels?panels.Detached:0;
                ok &= panels && panels.Hits==1 && filter.sharedMesh!=original &&
                    filter.sharedMesh.vertexCount==vertices && car.Body.linearVelocity==velocity;
                if(count>0) ok &= filter.sharedMesh.GetIndexCount(0)<indices && original.GetIndexCount(0)==indices;
                if(HasFlag("-damagePictures")) yield return CaptureProof("impact-"+level+".png");
                yield return new WaitForSeconds(.55f);
                car.Crumple(car.transform.right,1);
                count=panels?panels.Detached:0;
                ok &= panels && panels.Hits==2 && count>=1 && count<=2;
                if(panels) panels.Restore();
                yield return null;
                ok &= filter.sharedMesh==original && (!panels || panels.Detached==0);
                if(!ok) errors++;
                Debug.Log($"PANEL {(ok?"PASS":"FAIL")} {level} {car.Machine} parts={count}");
                director.GoToMenu();
                yield return null;
            }
            Debug.Log("PANEL COMPLETE failures="+errors);
        }
    }
}
#endif
