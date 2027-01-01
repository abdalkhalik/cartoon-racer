using System;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class UIManager
    {
        RectTransform _modeScreen, _modeChip;
        Text _modeClock;
        bool _showingStandings, _spectating;
        int _clockKey = -1;
        static readonly Color ModeNavy = new Color(.065f,.095f,.16f);
        static readonly Color ModeSlate = new Color(.11f,.16f,.25f);
        static readonly Color ModeMuted = new Color(.73f,.81f,.92f);

        static RectTransform ModeBox(Transform parent,string name,float x,float y,float w,float h)
            => UiKit.Box(name,parent,new Vector2(.5f,.5f),x,y,w,h);

        static Text ModeText(Transform parent,string value,int size,Color color,float y,float width,
                             float x=0,TextAnchor anchor=TextAnchor.MiddleCenter,bool semi=false)
        {
            var rect = ModeBox(parent,"Label",x,y,width,size*1.7f);
            return UiKit.Label("Text",rect,value,size,color,anchor,semi);
        }

        void CloseModeScreen()
        {
            if (_modeScreen != null)
            {
                _modeScreen.gameObject.SetActive(false);
                Build.SafeDestroy(_modeScreen.gameObject);
                _modeScreen = null;
            }
            _showingStandings = false;
            _clockKey = -1;
            if (_chaseHud) _chaseHud.gameObject.SetActive(false);
            if (_modeChip != null) _modeChip.gameObject.SetActive(false);
            if (_spectating)
            {
                _spectating = false;
                _speedGauge.gameObject.SetActive(true);
                _powerSlot.gameObject.SetActive(true);
                ApplyHudLayout(TouchControls.ShouldShow);
            }
        }

        RectTransform ModePanel(bool standings)
        {
            CloseModeScreen();
            _showingStandings = standings;
            _modeScreen = UiKit.Stretch("Race modes",_safeRoot);
            var backdrop = _modeScreen.gameObject.AddComponent<Image>();
            backdrop.color = new Color(.043f,.068f,.122f,1f);
            float width = standings ? 1000 : 1140;
            var content = ModeBox(_modeScreen,"Content",0,0,width,640);
            Vector2 size = _safeRoot.rect.size;
            if (size.x > 1 && size.y > 1)
                content.localScale = Vector3.one*Mathf.Min(1f,size.x/width,size.y/640f);
            return content;
        }

        internal void ChooseMode(int level,Action<MachineId?> campaign)
        {
            if (level < 0 || level >= Levels.All.Length) return;
            var panel = ModePanel(false);
            ModeText(panel,"Choose your race",46,UiKit.White,-246,750);
            UiKit.PlateButton(ModeBox(panel,"Back",-486,-246,122,50),"Back",21,ModeSlate,UiKit.White,CloseModeScreen);
            void Card(int column,string title,string description,string rules,Color tint,int start)
            {
                bool standard = column == 0, relay = column == 2, boss = column == 3;
                var card = ModeBox(panel,title,(column-1.5f)*278,30,264,463);
                UiKit.Plate(card,boss ? new Color(.19f,.15f,.29f) : ModeSlate,26);
                Texture Preview(int index) => UiKit.LevelPicture(index) ?? UiKit.LevelPlaceholderTexture(index);
                var photo = ModeBox(card,"Scenery",0,-157,244,123);
                var picture = UiKit.Picture(photo,Preview(level),18);
                Text status = null;
                if (relay)
                {
                    // Show the three parts of the race in one strip.
                    picture.enabled = false;
                    UiKit.Picture(ModeBox(photo,"Drive",-82,0,80,123),Preview(0),13);
                    picture = UiKit.Picture(ModeBox(photo,"Sail",0,0,80,123),Preview(5),13);
                    UiKit.Picture(ModeBox(photo,"Fly",82,0,80,123),Preview(3),13);
                }
                else if (!standard)
                {
                    var badge = ModeBox(photo,"Rule",60,32,104,38);
                    UiKit.Plate(badge,ModeNavy,14,false);
                    status = ModeText(badge,"00:30",20,tint,0,100);
                }
                ModeText(card,title,31,tint,-59,244);
                var detail = ModeText(card,description,18,Color.white,-18,246,semi:true);
                var award = ModeText(card,rules,16,ModeMuted,12,246,semi:true);
                var course = ModeText(card,"",20,UiKit.White,67,standard ? 242 : 151);
                course.resizeTextForBestFit = true;
                course.resizeTextMinSize = 13;
                course.resizeTextMaxSize = 20;
                var number = ModeText(card,"",15,ModeMuted,114,180,semi:true);
                int selected = start;
                MachineId? pick = null;
                var swap = ModeBox(card,"Vehicle",0,116,222,40);
                Text vehicleLabel = null;
                void RefreshRide()
                {
                    bool snow = Machines.CanChoose(selected,MachineId.Snowmobile);
                    bool hull = Machines.CanChoose(selected,MachineId.Airboat);
                    bool show = !relay && (snow || hull);
                    swap.gameObject.SetActive(show);
                    number.gameObject.SetActive(!show);
                    if (!show) return;
                    var id = pick ?? Machines.ForPlayer(Levels.All[selected].Vehicle,0);
                    vehicleLabel.text = "<   " + Machines.Info(id).Name + "   >";
                    vehicleLabel.color = pick.HasValue ? tint : UiKit.White;
                }
                UiKit.PlateButton(swap,"",16,ModeNavy,UiKit.White,() =>
                {
                    if (!pick.HasValue && Machines.CanChoose(selected,MachineId.Snowmobile)) pick = MachineId.Snowmobile;
                    else if (pick != MachineId.Airboat && Machines.CanChoose(selected,MachineId.Airboat)) pick = MachineId.Airboat;
                    else pick = null;
                    RefreshRide();
                });
                vehicleLabel = ModeText(swap,"",16,UiKit.White,0,216);
                vehicleLabel.raycastTarget = false;
                int count = relay ? RelayCourse.Names.Length : Levels.All.Length;
                void Select(int step)
                {
                    selected = (selected+step+count)%count;
                    pick = null;
                    RefreshRide();
                    course.text = relay ? RelayCourse.Names[selected] : Levels.All[selected].Name;
                    number.text = standard ? "Campaign" : $"{selected+1} / {count}";
                    int scene = relay ? RelayCourse.ThemeLevel(selected) : selected;
                    picture.texture = Preview(scene);
                    if (boss)
                    {
                        bool won = BossBattles.Cleared(selected);
                        var machine = BossBattles.Prize(selected);
                        status.text = won ? "Cleared" : "1 vs 1";
                        detail.text = "Beat " + BossBattles.For(selected).Name;
                        string vehicle = Machines.Info(machine).Name;
                        award.text = !Machines.Owns(machine) ? "Win the " + vehicle :
                            won ? vehicle + " owned" : "First win  +" + BossBattles.FirstWinPoints + " points";
                    }
                }
                Select(0);
                if (!standard)
                {
                    foreach (int dir in new[]{-1,1})
                        UiKit.PlateButton(ModeBox(card,"Cycle",dir*102,67,44,48),dir<0 ? "<" : ">",25,ModeNavy,UiKit.White,()=>Select(dir));
                }
                UiKit.PlateButton(ModeBox(card,"Race",0,178,226,63),standard ? "Race" : boss ? "Challenge" : relay ? "Start relay" : "Start knockout",
                    22,tint,UiKit.Ink,()=>
                    {
                        CloseModeScreen();
                        if (standard) { campaign(pick); return; }
                        HideMenus();
                        if (boss) GameDirector.Instance.StartBoss(selected,pick);
                        else if (relay) GameDirector.Instance.StartRelay(selected);
                        else GameDirector.Instance.StartKnockout(selected,pick);
                    });
            }
            Card(0,"Classic","Cross the finish line first","Earn stars and unlock tracks",UiKit.Yellow,level);
            Card(1,"Knockout","Last place is out every 30s","Be the last racer standing",new Color(1,.52f,.36f),level);
            Card(2,"Relay","Car, boat, then plane","Switch at the two gates",new Color(.25f,.85f,1),0);
            Card(3,"Boss Battle","","",BossLilac,level);
        }

        void ShowModeResults(RaceReport report)
        {
            PrepareMenuTransition();
            var panel = ModePanel(true);
            bool ko = report.Mode == RaceMode.Knockout;
            bool boss = report.Mode == RaceMode.Boss;
            ModeText(panel,(report.Mode == RaceMode.Event ? GameDirector.Instance.Rules.Title : ko ? "Knockout" : boss ? "Boss Battle" : "Relay") + "   /   " + report.CourseName,22,ModeMuted,-272,760);
            string title = report.PlayerPlace == 1 ? "Victory!" : "You placed " + report.PlayerPlace +
                RaceManager.Instance.PositionSuffix(report.PlayerPlace);
            if (report.Mode == RaceMode.Event) title = GameDirector.Instance.EventVerdict;
            if (boss) title = report.PlayerPlace == 1 ? "Boss defeated!" : BossBattles.For(report.LevelIndex).Name + " wins";
            ModeText(panel,title,44,Color.white,-214,740);
            bool bothDuelFinished=!GameDirector.Instance.SplitDuel || GameDirector.Instance.DuelBothFinished;
            for (int i=0; i<report.Order.Count; i++)
            {
                var r = report.Order[i];
                var line = ModeBox(panel,"Place",0,-134+i*59,650,52);
                UiKit.Plate(line,r.IsPlayer ? UiKit.Yellow : ModeSlate,14,false);
                Color ink = r.IsPlayer ? ModeNavy : Color.white;
                ModeText(line,""+r.Place,23,ink,0,44,-279);
                ModeText(line,GameDirector.Instance.SplitDuel ? (r.IsPlayer?"Player 1":"Player 2") : r.IsPlayer ? "You" : r.Name,22,ink,0,310,-88,TextAnchor.MiddleLeft);
                string time = $"{(int)r.Time/60}:{r.Time%60:00.00}";
                string result = ko ? r.Place==1 ? "Survivor" : $"Out at {Mathf.RoundToInt(r.Time)}s" : time;
                if (GameDirector.Instance.SplitDuel && r.Place==2 && !bothDuelFinished) result="DNF";
                if (boss && r.Place==2 && !report.BossRunnerUpFinished) result = "Behind at finish";
                if (RaceManager.Instance?.Chase!=null)
                    result=r.IsPlayer ? RaceManager.Instance.Chase.Health+" HP" : "Patrol";
                ModeText(line,result,19,ink,0,218,182,TextAnchor.MiddleRight,true);
            }
            if (boss) BossPrizePanel(panel, report);
            ModeText(panel,$"+{report.Points.Total} points   /   {report.CoinsCollected} coins collected",21,UiKit.Yellow,170,690);
            UiKit.PlateButton(ModeBox(panel,"Menu",-168,249,310,62),"Main menu",23,ModeSlate,Color.white,()=>OnBackToMenu?.Invoke());
            if (GameDirector.Instance.LocalDuel) return;
            UiKit.PlateButton(ModeBox(panel,"Retry",168,249,310,62),"Race again",23,UiKit.Yellow,UiKit.Ink,()=>OnRestart?.Invoke());
        }

        RectTransform _chaseHud;
        Image _healthFill;
        Text _chaseStatus;
        int _chaseHp=-1, _chaseLead=-1;
        bool _chaseFlash;

        void ShowChase(RaceManager manager)
        {
            var run=manager.Chase;
            if(!_chaseHud)
            {
                _chaseHud=UiKit.Box("Escape",_hudPanel,new Vector2(.5f,1),0,20,346,61);
                UiKit.SolidRect(_chaseHud,new Color(.035f,.06f,.11f,.91f),18);
                var corner=new Vector2(0,1);
                var heart=UiKit.Box("Health",_chaseHud,corner,13,11,38,38).gameObject.AddComponent<Image>();
                heart.sprite=ControlArt.Get("i_heart");
                heart.color=ControlArt.Red;
                heart.raycastTarget=false;
                _chaseStatus=UiKit.Label("Pursuit",UiKit.Box("Status",_chaseHud,corner,57,1,273,31),"",20,UiKit.White,TextAnchor.MiddleCenter);
                var bar=UiKit.Box("Rail",_chaseHud,corner,57,37,270,12);
                UiKit.SolidRect(bar,new Color(.24f,.28f,.35f),6);
                _healthFill=UiKit.SolidRect(UiKit.Box("Remaining",bar,corner,0,0,270,12),ControlArt.Green,6);
                _chaseHp=_chaseLead=-1;
            }
            if(!_chaseHud.gameObject.activeSelf) _chaseHud.gameObject.SetActive(true);
            int lead=Mathf.CeilToInt(Mathf.Max(0,PursuitRun.Lead-manager.RaceTime));
            bool flash=manager.RaceTime-run.HitAt<.65f;
            if(_chaseHp==run.Health && lead==_chaseLead && flash==_chaseFlash) return;
            _chaseHp=run.Health;
            _chaseLead=lead;
            _chaseFlash=flash;
            _chaseStatus.text=lead>0?"Head start   "+lead+"s":flash?"Ram hit!":"Reach the finish";
            _chaseStatus.color=flash?ControlArt.Red:lead>0?UiKit.Yellow:Color.white;
            _healthFill.rectTransform.sizeDelta=new Vector2(run.Health*2.7f,12);
            _healthFill.color=flash || run.Health<=25?ControlArt.Red:run.Health<=50?UiKit.Yellow:ControlArt.Green;
        }

        bool UpdateModeDisplay(RaceManager manager)
        {
            bool ko = manager.Mode == RaceMode.Knockout;
            if (!_playerProgress) return false;
            // Hit alerts, stunts and hints use the same space below the clock.
            if (_bannerPlate != null && _bannerPlate.gameObject.activeSelf)
            {
                _stuntPlate.gameObject.SetActive(false);
                _hintPlate.gameObject.SetActive(false);
            }
            else if (_stuntFeedActive && !_hintPlate.gameObject.activeSelf)
                _stuntPlate.gameObject.SetActive(true);
            var world = manager.Track?.World;
            bool special = ko || manager.Mode == RaceMode.Relay;
            var duel = manager.Duel;
            bool notice = world != null && manager.RaceTime < world.NoticeUntil &&
                manager.State == RaceState.Racing && (!ko || manager.UntilCut > 5f);
            if(manager.Chase!=null)
            {
                if (_modeChip && _modeChip.gameObject.activeSelf) _modeChip.gameObject.SetActive(false);
                ShowChase(manager);
                return false;
            }
            if (_chaseHud && _chaseHud.gameObject.activeSelf) _chaseHud.gameObject.SetActive(false);
            if (manager.Mode == RaceMode.Event)
            {
                var director = GameDirector.Instance;
                if (!_modeChip) {
                    _modeChip = UiKit.Box("Mode clock",_hudPanel,new Vector2(.5f,1),0,22,284,50);
                    UiKit.Plate(_modeChip,ModeNavy,23,false);
                    _modeClock = UiKit.Label("Clock",_modeChip,"",21,Color.white,TextAnchor.MiddleCenter);
                }
                _modeChip.gameObject.SetActive(true);
                _modeClock.text = director.EventClock;
                _modeClock.color = UiKit.Yellow;
                return false;
            }
            if (!special && !notice && duel == null)
            {
                if (_modeChip && _modeChip.gameObject.activeSelf) _modeChip.gameObject.SetActive(false);
                return false;
            }
            if (_modeChip == null)
            {
                _modeChip = UiKit.Box("Mode clock",_hudPanel,new Vector2(.5f,1),0,22,284,50);
                UiKit.Plate(_modeChip,ModeNavy,23,false);
                _modeClock = UiKit.Label("Clock",_modeChip,"",21,Color.white,TextAnchor.MiddleCenter);
            }
            if (duel != null && (!notice || duel.State != BossDuel.Phase.Ready))
            {
                ShowDuelClock(duel,manager.RaceTime);
                return false;
            }
            bool outNow = ko && _playerProgress.Finished;
            if (outNow)
            {
                _spectating = true;
                if (_touch != null) _touch.SetVisible(false);
                _speedGauge.gameObject.SetActive(false);
                _powerSlot.gameObject.SetActive(false);
                _nextPowerSlot.gameObject.SetActive(false);
                _desktopActionSign.gameObject.SetActive(false);
                HideWrongWay();
            }
            int left = Mathf.CeilToInt(manager.UntilCut);
            int leg = _playerProgress.RelayLeg;
            int key = ko ? 100*manager.ActiveCount+left+(outNow?1000:0) : 2000+leg;
            if (notice) key = 3000 + 100*world.NoticeId + (ko ? left : leg);
            if (_clockKey == key) return special;
            _modeChip.gameObject.SetActive(true);
            _clockKey = key;
            _modeChip.sizeDelta = new Vector2(notice ? Mathf.Clamp(_hudPanel.rect.width-670,235,378) : 284,50);
            _modeClock.resizeTextForBestFit = true;
            _modeClock.resizeTextMinSize = 13;
            _modeClock.resizeTextMaxSize = 21;
            if (notice)
            {
                _modeClock.text = world.Notice + (ko ? "   " + left + "s" : "");
                _modeClock.color = UiKit.Yellow;
                if (!special) return false;
            }
            _lapHeaderLabel.text = ko ? "Left" : "Leg";
            _lapLabel.text = ko ? manager.ActiveCount.ToString() : (leg+1)+"/3";
            if (notice) return true;
            _modeClock.color = ko ? left<=5 ? new Color(1,.42f,.28f) : UiKit.Yellow : new Color(.42f,.89f,1);
            _modeClock.text = ko ? (outNow ? "Spectating" : "Elimination") + "   " + left + "s" :
                leg == 0 ? "Car   /   Blue gate" : leg == 1 ? "Boat   /   Gold gate" : "Plane   /   Finish";
            return true;
        }
    }
}
