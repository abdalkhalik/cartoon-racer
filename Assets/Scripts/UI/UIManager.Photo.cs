using System.Collections;
using UnityEngine;

namespace CartoonRacer
{
    public partial class UIManager
    {
        RectTransform photoPanel;
        Camera lens;
        Vector3 cameraPoint;
        Quaternion cameraAngle;
        bool restoreFollow;
        float yaw, range, elevation;

        void OpenPhoto()
        {
            lens = Camera.main;
            if (!lens || !GameDirector.Instance.PlayerCar || photoPanel) return;
            var follow = lens.GetComponent<CameraFollow>();
            restoreFollow = follow && follow.enabled;
            if (follow) follow.enabled=false;
            cameraPoint=lens.transform.position;
            cameraAngle=lens.transform.rotation;
            _hudPanel.gameObject.SetActive(false);
            _pauseOverlay.gameObject.SetActive(false);
            photoPanel = UiKit.Stretch("Viewfinder",_overlayRoot);
            yaw=145; range=7; elevation=2;
            void Key(string text,float x,float width,System.Action action)
            {
                var k=UiKit.Box(text,photoPanel,new Vector2(.5f,0),x,30,width,68);
                UiKit.PlateButton(k,text,23,UiKit.White,UiKit.Ink,action);
            }
            Key("Back",-479,145,ClosePhoto);
            Key("<",-326,98,()=>Orbit(-15,0,0));
            Key(">",-209,98,()=>Orbit(15,0,0));
            Key("Near",-66,146,()=>Orbit(0,-1,0));
            Key("Far",93,138,()=>Orbit(0,1,0));
            Key("Height",249,144,()=>Orbit(0,0,1));
            Key("Save",455,205,()=>StartCoroutine(Snap()));
            Orbit(0,0,0);
        }

        void Orbit(float angle,float zoom,float rise)
        {
            yaw+=angle;
            range=Mathf.Clamp(range+zoom,4,16);
            elevation+=rise;
            if (elevation>7) elevation=1;
            var target=GameDirector.Instance.PlayerCar.transform;
            var center=target.position+Vector3.up;
            var offset=Quaternion.Euler(0,target.eulerAngles.y+yaw,0)*Vector3.back*range+Vector3.up*(elevation-1);
            lens.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset));
        }

        IEnumerator Snap()
        {
            var panel=photoPanel;
            panel.gameObject.SetActive(false);
            yield return new WaitForEndOfFrame();
            if (!panel) yield break;
            string file="Racer-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png";
            var picture=ScreenCapture.CaptureScreenshotAsTexture();
            bool ok=false;
            try
            {
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,file),picture.EncodeToPNG());
                ok=true;
            }
            catch(System.Exception e) { Debug.LogWarning(e.Message); }
            finally { Destroy(picture); }
            panel.gameObject.SetActive(true);
            UiKit.Box("Saved",panel,new Vector2(.5f,1),0,24,970,62);
            var toast=panel.GetChild(panel.childCount-1);
            UiKit.Plate((RectTransform)toast,UiKit.Ink,18);
            UiKit.Label("Path",toast,ok ? "Saved in app files   /   "+file : "Unable to save photo",22,Color.white);
            yield return new WaitForSecondsRealtime(2);
            if (toast) Destroy(toast.gameObject);
        }

        void ClosePhoto()
        {
            if(!photoPanel) return;
            if(lens)
            {
                lens.transform.SetPositionAndRotation(cameraPoint,cameraAngle);
                if(lens.TryGetComponent<CameraFollow>(out var follow)) follow.enabled=restoreFollow;
            }
            Destroy(photoPanel.gameObject);
            photoPanel=null;
            _hudPanel.gameObject.SetActive(true);
            _pauseOverlay.gameObject.SetActive(true);
        }
    }
}
