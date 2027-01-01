using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CartoonRacer
{
    public partial class GameDirector
    {
        internal bool SplitDuel => Mode==RaceMode.Event && Rules?.Kind==EventKind.Split;
        internal bool DuelBothFinished { get; private set; }
        Camera leftEye, rightEye;
        Rect fullFrame;
        float graceStart;

        void StartSplit()
        {
            var first=_race.PlayerProgress;
            var second=_race.Racers[0];
            second.RacerName="Player 2";
            if(!IsAutomatedRun())
            {
                first.GetComponent<PlayerCarController>().enabled=false;
                second.GetComponent<AICarController>().enabled=false;
            }
            DuelBothFinished=false;
            graceStart=-1;
            leftEye=_camera.GetComponent<Camera>();
            fullFrame=leftEye.rect;
            // FastFinish owns a single full-screen blit. Use URP's per-camera resolve
            // so each viewport retains its own colour buffer and the other half survives.
            FastFinish.Off();
            var extra=leftEye.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing=LookSettings.Level!=GraphicsLevel.Low;
            rightEye=new GameObject("Player 2 view").AddComponent<Camera>();
            rightEye.CopyFrom(leftEye);
            rightEye.depth=leftEye.depth+1;
            var other=rightEye.GetUniversalAdditionalCameraData();
            other.SetRenderer(GraphicsQuality.RendererFor(LookSettings.Level,GraphicsQuality.Asset?.name??""));
            other.renderPostProcessing=extra.renderPostProcessing;
            other.antialiasing=extra.antialiasing;
            leftEye.rect=new Rect(0,0,.5f,1);
            rightEye.rect=new Rect(.5f,0,.5f,1);
            rightEye.gameObject.AddComponent<CameraFollow>().SetTarget(second.transform);
            _camera.SetTarget(first.transform);
            _ui.StartDuelHud();
        }

        void TickSplit()
        {
            if(!rightEye || Time.timeScale==0) return;
            rightEye.farClipPlane=leftEye.farClipPlane;
            var first=_race.PlayerProgress;
            var second=_race.Racers[0];
            if(!IsAutomatedRun())
            {
                if(!first.Finished) first.Car.Input=_ui.DuelInput(0);
                if(!second.Finished) second.Car.Input=_ui.DuelInput(1);
            }
            if(!first.Finished && !second.Finished) return;
            if(graceStart<0) graceStart=_race.RaceTime;
            if(first.Finished && second.Finished || _race.RaceTime-graceStart>=45)
            {
                DuelBothFinished=first.Finished && second.Finished;
                _race.CompleteDeferredFinish();
            }
        }

        void StopSplit()
        {
            if(!leftEye) return;
            if(rightEye)
            {
                rightEye.gameObject.SetActive(false);
                Destroy(rightEye.gameObject);
                rightEye=null;
            }
            leftEye.rect=fullFrame;
            GraphicsQuality.ApplyToCamera(leftEye,LookSettings.Level);
            leftEye=null;
            if(_ui) _ui.StopDuelHud();
        }
    }
}
