using UnityEngine;

// V is free: M remains the thunder potion key.
// Карта: этажи замка, окрестности и Хогсмид. Клик по помещению или точке — выбор; открытые точки — перемещение.
// Всё окно рисуется в логических единицах (1080p) и масштабируется под экран и размер шрифта из настроек.
public class CastleMap : MonoBehaviour
{
    public static CastleMap I;
    public static int ChangedFrame = -1;
    public int level;
    public int selected = -1, selectedWp = -1;
    public Vector3? selectedPoint;
    public Vector3? target;
    Vector2 scroll;
    float zoom = 1;
    Vector2 pan;
    SideQuest selectedQuest;
    GUIStyle label, small, head, title, hint, tag, qTag, hereTag, roomTag, chip;
    int styleKey = -1;
    Rect canvas;
    public static readonly Rect Bounds = new Rect(-55,-30,110,215);
    public static readonly Rect VillageArea = new Rect(110,-200,120,90);
    const int Outskirts = 3, Village = 4;
    static readonly Color WpOn = new(0.45f,0.9f,1f), Dark = new(0.45f,1f,0.4f);
    static readonly Color Gold = new(1f,.83f,.45f), Frame = new(.75f,.58f,.28f), Vault = new(1f,.55f,.1f), Merlin = new(1f,.92f,.35f), Activity = new(1f,.7f,.95f);
    // Фильтры слоёв карты окрестностей.
    public bool showLabels = true, showMerlin = true, showActivities = true, showQuests = true;

    // Логический размер экрана: всё окно карты рисуется под матрицей масштаба.
    // На карте шрифт растёт не больше чем в 1,25 раза: иначе сама схема становится слишком маленькой и подписи слипаются.
    static float K => Mathf.Max(.6f, Screen.height / 1080f) * Mathf.Min(GameSettings.FontScale, 1.25f);
    static float LW => Screen.width / K;
    static float LH => Screen.height / K;

    void Awake(){I=this;useGUILayout=false;}
    public static bool InVillage(Vector3 p)=>VillageArea.Contains(new Vector2(p.x,p.z));
    public void Open()
    {
        var p=GameManager.I.player.transform.position;
        level=CastleLocations.Current(p)=="Окрестности Хогвартса"?(InVillage(p)?Village:Outskirts):CastleLocations.Floor(p);
        MapArt.Prepare();
        zoom=1; pan=Vector2.zero; ChangedFrame=Time.frameCount; GameState.Set(GameMode.Map);
    }
    public void Close(){ChangedFrame=Time.frameCount;GameState.Set(GameMode.Play);}
    public void Select(int index){selectedQuest=null;selected=index;selectedWp=-1;selectedPoint=null;target=CastleLocations.All[index].spawn;}
    public void SelectWaypoint(int index){selectedQuest=null;selectedWp=index;selected=-1;selectedPoint=null;target=RoomServices.Waypoints[index].pos;}
    public void SelectPoint(Vector3 p){selectedQuest=null;selectedPoint=RoomServices.SafeOutdoor(p);selected=-1;selectedWp=-1;target=selectedPoint;}
    public void SelectSideQuest(SideQuest quest)
    {
        var pos=SideQuests.I.Marker(quest);
        if(!pos.HasValue)return;
        selectedQuest=quest;selected=selectedWp=-1;selectedPoint=null;target=null;
        if(quest.state==SQState.Active||quest.state==SQState.Ready)SideQuests.I.Focus(quest);
        level=TabOf(pos.Value);pan=Vector2.zero;zoom=1;
    }
    public static Vector3 Unproject(Vector2 v,Rect area,Rect world)
        => new Vector3(world.xMin+(v.x-area.x)/area.width*world.width,0,world.yMin+(area.yMax-v.y)/area.height*world.height);
    public static Vector2 Project(Vector3 p, Rect area, Rect world)
        => new Vector2(area.x+(p.x-world.xMin)/world.width*area.width,area.yMax-(p.z-world.yMin)/world.height*area.height);
    void Update()
    {
        // Автотест управляет картой сам: случайные нажатия в окне игры не должны её открывать.
        if(SmokeTest.Requested)return;
        if(GameState.Playing && Input.GetKeyDown(KeyCode.V)) Open();
        else if(GameState.Mode==GameMode.Map && (Input.GetKeyDown(KeyCode.V)||Input.GetKeyDown(KeyCode.Escape)))Close();
    }
    static void Box(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
    static void Outline(Rect r,Color c,float t){Box(new Rect(r.x,r.y,r.width,t),c);Box(new Rect(r.x,r.yMax-t,r.width,t),c);Box(new Rect(r.x,r.y,t,r.height),c);Box(new Rect(r.xMax-t,r.y,t,r.height),c);}

    void Styles()
    {
        int key=Screen.height*10+GameSettings.Font;
        if(key==styleKey&&label!=null)return;
        styleKey=key;
        label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true,fontSize=15};
        small=new GUIStyle(GUI.skin.label){wordWrap=true,fontSize=15};
        small.normal.textColor=new Color(.92f,.92f,.95f);
        head=new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold};
        head.normal.textColor=Gold;
        title=new GUIStyle(GUI.skin.label){fontSize=30,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
        title.normal.textColor=Gold;
        hint=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
        tag=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=false,fontSize=14};
        qTag=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=16};
        hereTag=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=15};
        roomTag=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,wordWrap=true};
        chip=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=15,wordWrap=false};
    }

    // Текст с тенью — читается и на пергаменте, и на снимке сверху.
    static void Shadowed(Rect r,string t,GUIStyle st,Color c)
    {
        st.normal.textColor=new Color(0,0,0,.85f);GUI.Label(new Rect(r.x+1.5f,r.y+1.5f,r.width,r.height),t,st);
        st.normal.textColor=c;GUI.Label(r,t,st);
    }

    Rect BaseWorld()
    {
        if(level==Village)
        {
            float h=VillageArea.width*canvas.height/Mathf.Max(1,canvas.width);
            return new Rect(VillageArea.x,VillageArea.center.y-h/2,VillageArea.width,h);
        }
        // Пропорции как у окна карты: мир не растягивается, по краям видно то, что рядом (горы, лес).
        var b=level==Outskirts?MapArt.OutskirtsView:Bounds;
        float aspect=canvas.width/Mathf.Max(1,canvas.height);
        if(b.width/b.height<aspect){float w=b.height*aspect;return new Rect(b.center.x-w/2,b.y,w,b.height);}
        float hh=b.width/aspect;return new Rect(b.x,b.center.y-hh/2,b.width,hh);
    }

    void OnGUI()
    {
        if(GameManager.I==null || GameManager.I.player==null)return;
        Styles();
        var pc=GameManager.I.player;
        GUI.depth=-10;
        GUI.matrix=Matrix4x4.Scale(new Vector3(K,K,1));
        if(GameState.Mode!=GameMode.Map){if(GameState.Playing)DrawMini(pc);GUI.matrix=Matrix4x4.identity;return;}
        DrawFull(pc);
        GUI.matrix=Matrix4x4.identity;
    }

    // Мини-карта в углу, название места и подсказки взаимодействия.
    void DrawMini(PlayerController pc)
    {
        var r=new Rect(14,14,230,175);
        Box(new Rect(r.x-3,r.y-3,r.width+6,r.height+6),new Color(0,0,0,.6f));
        Box(r,new Color(.05f,.08f,.12f,.9f));
        var miniWorld=new Rect(pc.transform.position.x-42,pc.transform.position.z-32,84,64);
        int miniTab=TabOf(pc.transform.position);
        GUI.BeginGroup(r);
        DrawPlan(new Rect(0,0,r.width,r.height),miniWorld,miniTab>=Outskirts?Outskirts:miniTab,false);
        GUI.EndGroup();
        Outline(r,Frame,2);
        Shadowed(new Rect(r.x+4,r.y+2,20,20),"С",tag,Gold);
        var place=CastleLocations.Current(pc.transform.position);
        var info=place+"   [V] карта"+(target.HasValue?"\nДо цели: "+Vector3.Distance(pc.transform.position,target.Value).ToString("0")+" м":"");
        float ih=small.CalcHeight(new GUIContent(info),r.width-12)+8;
        Box(new Rect(r.x-3,r.yMax+5,r.width+6,ih),new Color(0,0,0,.55f));
        Shadowed(new Rect(r.x+4,r.yMax+8,r.width-8,ih),info,small,new Color(.95f,.95f,1f));
        string text;
        var door=CastleDoor.Nearby(pc.transform.position);
        if(door!=null)text="[E] "+door.label;
        else text=Mount.Hint(pc)??QuestManager.I.InteractionHint()??RoomServices.Hint(pc);
        if(text!=null)Shadowed(new Rect(LW*.2f,LH*.57f,LW*.6f,40),text,hint,Gold);
    }

    void DrawFull(PlayerController pc)
    {
        float W=LW,H=LH;
        Box(new Rect(0,0,W,H),new Color(.06f,.045f,.03f,.98f));
        GUI.Label(new Rect(22,8,600,44),"Карта Хогвартса",title);
        if(Button(new Rect(W-170,12,150,38),"Закрыть [V]",false))Close();
        // Вкладки.
        string[] tabs={"Подземелье","Первый этаж","Галерея","Башня","Окрестности","Хогсмид"};
        float tx=22;
        for(int i=0;i<tabs.Length;i++)
        {
            float w=chip.CalcSize(new GUIContent(tabs[i])).x+36;
            var b=new Rect(tx,56,w,36);
            bool on=level==i-1;
            Box(b,on?new Color(.55f,.42f,.15f,1):new Color(.14f,.12f,.1f,1));
            if(on)Box(new Rect(b.x,b.yMax-3,b.width,3),Gold);
            Shadowed(b,tabs[i],chip,on?Color.white:new Color(.82f,.78f,.7f));
            if(GUI.Button(b,GUIContent.none,GUIStyle.none)&&!on){level=i-1;pan=Vector2.zero;zoom=1;}
            tx+=w+6;
        }
        // Фильтры слоёв — только для окрестностей и Хогсмида.
        if(level>=Outskirts)
        {
            float fx=tx+24;
            Shadowed(new Rect(fx,56,90,36),"Показать:",tag,new Color(.75f,.72f,.65f));fx+=92;
            Chip(ref fx,"Подписи",ref showLabels);
            Chip(ref fx,"Поручения",ref showQuests);
            if(level==Outskirts){Chip(ref fx,"Мерлин",ref showMerlin);Chip(ref fx,"Активности",ref showActivities);}
        }

        float sideW=360;
        canvas=new Rect(22,102,W-sideW-44,H-102-16);
        Box(new Rect(canvas.x-5,canvas.y-5,canvas.width+10,canvas.height+10),Frame);
        Box(new Rect(canvas.x-2,canvas.y-2,canvas.width+4,canvas.height+4),new Color(.12f,.09f,.05f));
        var baseWorld=BaseWorld();
        var world=new Rect(baseWorld.center+pan-baseWorld.size/(zoom*2),baseWorld.size/zoom);
        var ev=Event.current;
        if(canvas.Contains(ev.mousePosition) && ev.type==EventType.ScrollWheel){zoom=Mathf.Clamp(zoom-ev.delta.y*.08f,1,4);ev.Use();}
        if(canvas.Contains(ev.mousePosition)&&ev.type==EventType.MouseDrag&&ev.button==1){pan+=new Vector2(-ev.delta.x/canvas.width*world.width,ev.delta.y/canvas.height*world.height);ev.Use();}
        GUI.BeginGroup(canvas);
        var area=new Rect(0,0,canvas.width,canvas.height);
        DrawPlan(area,world,level,true);
        // Клик по пустому месту окрестностей или Хогсмида — своя точка перемещения.
        var e2=Event.current;
        if(level>=Outskirts&&e2.type==EventType.MouseDown&&e2.button==0&&e2.mousePosition.y>48&&e2.mousePosition.y<area.height-40&&area.Contains(e2.mousePosition))
        {SelectPoint(Unproject(e2.mousePosition,area,world));e2.Use();}
        Compass(new Vector2(area.width-46,area.height-90));
        ScaleBar(area,world);
        Box(new Rect(0,area.height-30,area.width,30),new Color(0,0,0,.55f));
        Shadowed(new Rect(0,area.height-30,area.width,30),"ЛКМ — выбрать место или точку   ·   колесо — масштаб   ·   ПКМ с зажатием — сдвиг"+(level>=Outskirts?"   ·   клик по пустому месту — своя точка":""),tag,new Color(.9f,.9f,.9f));
        GUI.EndGroup();

        int hereTab=TabOf(pc.transform.position);
        if(hereTab!=level&&!(hereTab>=Outskirts&&level>=Outskirts))
        {
            var hr=new Rect(canvas.xMax-340,canvas.yMax-78,330,36);
            if(Button(hr,"Вы сейчас: "+TabNames[hereTab+1]+" — показать",false)){level=hereTab;pan=Vector2.zero;zoom=1;}
        }
        // Баннер цели: где она и кнопка, чтобы открыть нужную вкладку.
        var qt=QuestTarget(out var qTitle,out var qCol);
        if(qt.HasValue)
        {
            int tab=TabOf(qt.Value);
            var txt="Цель: "+qTitle+" — "+TabNames[tab+1];
            var hs=new GUIStyle(head){alignment=TextAnchor.MiddleLeft,wordWrap=false,clipping=TextClipping.Clip};
            float bw=Mathf.Min(hs.CalcSize(new GUIContent(txt)).x+(tab!=level?160:30),canvas.width-20);
            var br=new Rect(canvas.x+10,canvas.y+8,bw,36);
            Box(br,new Color(0,0,0,.78f));Box(new Rect(br.x,br.y,5,br.height),qCol);
            Shadowed(new Rect(br.x+14,br.y,br.width-(tab!=level?150:20),br.height),txt,hs,qCol);
            if(tab!=level&&Button(new Rect(br.xMax-132,br.y+4,124,28),"Показать",true)){level=tab;pan=Vector2.zero;zoom=1;}
        }
        DrawSide(pc,new Rect(W-sideW-10,102,sideW,H-118));
    }

    void Chip(ref float x,string text,ref bool on)
    {
        float w=chip.CalcSize(new GUIContent(text)).x+34;
        var r=new Rect(x,60,w,28);
        Box(r,on?new Color(.2f,.45f,.5f,1):new Color(.14f,.12f,.1f,1));
        Box(new Rect(r.x+8,r.center.y-5,10,10),on?WpOn:new Color(.4f,.4f,.4f));
        Shadowed(new Rect(r.x+14,r.y,r.width-14,r.height),text,chip,on?Color.white:new Color(.6f,.6f,.6f));
        if(GUI.Button(r,GUIContent.none,GUIStyle.none))on=!on;
        x+=w+6;
    }

    bool Button(Rect r,string text,bool primary)
    {
        bool hover=r.Contains(Event.current.mousePosition);
        Box(r,primary?new Color(.55f,.42f,.15f,hover?1:.92f):new Color(.16f,.18f,.25f,hover?1:.92f));
        Box(new Rect(r.x,r.yMax-3,r.width,3),primary?Gold:new Color(.5f,.55f,.7f));
        Shadowed(r,text,chip,Color.white);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    // Компас: стрелка на север.
    void Compass(Vector2 c)
    {
        Box(new Rect(c.x-26,c.y-26,52,52),new Color(0,0,0,.45f));
        Box(new Rect(c.x-2,c.y-20,4,20),new Color(1f,.35f,.3f));
        Box(new Rect(c.x-2,c.y,4,18),new Color(.9f,.9f,.9f));
        Box(new Rect(c.x-18,c.y-1,36,2),new Color(.7f,.7f,.7f,.8f));
        Shadowed(new Rect(c.x-15,c.y-46,30,20),"С",chip,new Color(1f,.4f,.35f));
    }

    // Масштабная линейка: подбирается длина 5–200 м, которая хорошо влезает.
    void ScaleBar(Rect area,Rect world)
    {
        float ppm=area.width/world.width;
        float[] steps={5,10,25,50,100,200};
        float m=steps[steps.Length-1];
        foreach(var s in steps)if(s*ppm>=70){m=s;break;}
        float len=m*ppm;
        var at=new Vector2(16,area.height-50);
        Box(new Rect(at.x-6,at.y-22,len+70,32),new Color(0,0,0,.5f));
        Box(new Rect(at.x,at.y,len,4),Color.white);
        Box(new Rect(at.x,at.y-6,2,10),Color.white);Box(new Rect(at.x+len-2,at.y-6,2,10),Color.white);
        Shadowed(new Rect(at.x+len+4,at.y-14,64,22),m+" м",tag,Color.white);
    }

    void DrawSide(PlayerController pc,Rect side)
    {
        float legendH=level>=Outskirts?44+11*21+10:44+4*21+10;
        float cardH=SelectionCard(pc,side,legendH);
        var listRect=new Rect(side.x,side.y,side.width,side.height-legendH-(cardH>0?cardH+10:0)-10);
        DrawList(listRect);
        Legend(new Rect(side.x,side.yMax-legendH,side.width,legendH));
    }

    // Карточка выбранного места и кнопка перемещения.
    float SelectionCard(PlayerController pc,Rect side,float legendH)
    {
        string ttl=null,detail=null;System.Action go=null;
        if(selectedQuest!=null){ttl=selectedQuest.title;detail=selectedQuest.desc+"\n"+selectedQuest.Progress;}
        else if(selected>=0)
        {
            var l=CastleLocations.All[selected];ttl=l.name;detail=l.detail;
            int s=selected;go=()=>RoomServices.I.Travel(s);
        }
        else if(selectedWp>=0)
        {
            var w=RoomServices.Waypoints[selectedWp];ttl=w.name;detail=w.detail;
            int s=selectedWp;go=()=>RoomServices.I.TravelTo(s);
        }
        else if(selectedPoint.HasValue)
        {
            var pt=selectedPoint.Value;ttl="Своя точка";detail=$"x {pt.x:0}, z {pt.z:0} · {Vector3.Distance(pc.transform.position,pt):0} м от вас";
            go=()=>RoomServices.I.TravelToPoint(pt);
        }
        if(ttl==null)return 0;
        float textH=small.CalcHeight(new GUIContent(detail??""),side.width-24);
        float h=Mathf.Min(48+textH+(go!=null?58:12),side.height*.45f);
        var r=new Rect(side.x,side.yMax-legendH-10-h,side.width,h);
        Box(r,new Color(.1f,.08f,.06f,1));Outline(r,Frame,2);
        GUI.Label(new Rect(r.x+12,r.y+8,r.width-24,32),ttl,head);
        GUI.Label(new Rect(r.x+12,r.y+42,r.width-24,textH),detail,small);
        if(go!=null)
        {
            bool can=!RoomServices.Threatened&&pc.inventory.galleons>=25;
            var b=new Rect(r.x+12,r.yMax-50,r.width-24,40);
            GUI.enabled=can;
            if(Button(b,RoomServices.Threatened?"Нельзя: "+RoomServices.ThreatReason:"Переместиться — 25 г.",true))go();
            GUI.enabled=true;
        }
        return h;
    }

    void Legend(Rect r)
    {
        Box(r,new Color(.1f,.08f,.06f,1));Outline(r,Frame,2);
        GUI.Label(new Rect(r.x+12,r.y+6,r.width,28),"Обозначения",head);
        var items=level>=Outskirts
            ? new (Color c,string t,int shape)[]{(WpOn,"Точка перемещения",1),(new Color(1f,.4f,.8f),"Своя точка",0),(Dark,"Тёмные маги",0),(Vault,"Хранилище (Алохомора)",0),(Merlin,"Испытание Мерлина",0),(Activity,"Мини-игры",0),(new Color(.75f,.45f,1f),"Кольцо — место главы",3),(WpOn,"Поручение: ? взять · ◆ в пути",2),(new Color(.35f,1f,.5f),"Поручение: ! сдать",2),(new Color(1f,.83f,.3f),"Цель задания",2)}
            : new (Color c,string t,int shape)[]{(new Color(1f,.85f,.4f),"Выбранная комната",0),(new Color(.65f,1,.65f),"Проход между комнатами",0),(new Color(1f,.83f,.3f),"Цель задания",2)};
        float y=r.y+38;
        foreach(var it in items)
        {
            var sw=new Rect(r.x+14,y+4,14,14);
            if(it.shape==3){GUI.color=it.c;GUI.DrawTexture(new Rect(sw.x-2,sw.y-2,18,18),MapArt.Ring);GUI.color=Color.white;}
            else{Box(new Rect(sw.x-1,sw.y-1,16,16),Color.black);Box(sw,it.c);}
            if(it.shape==1)Box(new Rect(sw.x+4,sw.y+4,6,6),new Color(.05f,.1f,.15f));
            GUI.Label(new Rect(r.x+38,y,r.width-46,22),it.t,small);
            y+=21;
        }
        var me=new Rect(r.x+14,y+3,14,14);
        GUI.color=new Color(1f,.92f,.4f);GUI.DrawTexture(me,MapArt.Arrow);GUI.color=Color.white;
        GUI.Label(new Rect(r.x+38,y,r.width-46,22),"Вы и направление взгляда",small);
    }

    void DrawList(Rect listRect)
    {
        Box(listRect,new Color(.1f,.08f,.06f,1));Outline(listRect,Frame,2);
        var inner=new Rect(listRect.x+8,listRect.y+8,listRect.width-12,listRect.height-16);
        float bw=inner.width-22;
        // Высота содержимого считается тем же проходом, что и отрисовка.
        float total=ListPass(bw,false);
        scroll=GUI.BeginScrollView(inner,scroll,new Rect(0,0,bw,total));
        ListPass(bw,true);
        GUI.EndScrollView();
    }

    float ListPass(float bw,bool draw)
    {
        float y=0;
        if(SideQuests.I!=null&&showQuests)
        {
            bool header=false;
            foreach(var quest in SideQuests.I.all)
            {
                if(!SideQuests.I.Marker(quest).HasValue)continue;
                if(!header){if(draw)GUI.Label(new Rect(4,y,bw,28),"Поручения и уроки",head);y+=32;header=true;}
                string state=quest.state==SQState.Available?"? Взять":quest.state==SQState.Ready?"! Сдать":"◆ Выполнить";
                string caption=state+": "+quest.title+"\n"+quest.giverName;
                float height=Mathf.Max(52,small.CalcHeight(new GUIContent(caption),bw-24)+14);
                if(draw)
                {
                    var button=new Rect(0,y,bw,height);
                    var col=quest.state==SQState.Ready?new Color(.55f,1f,.65f):WpOn;
                    bool sel=selectedQuest==quest;
                    Box(button,sel?Gold:new Color(.2f,.18f,.15f));
                    Box(new Rect(button.x+2,button.y+2,button.width-4,button.height-4),new Color(.06f,.08f,.12f,1));
                    Box(new Rect(button.x+2,button.y+2,5,button.height-4),col);
                    GUI.Label(new Rect(button.x+14,button.y+7,button.width-20,button.height-12),caption,small);
                    if(GUI.Button(button,GUIContent.none,GUIStyle.none))SelectSideQuest(quest);
                }
                y+=height+6;
            }
            if(header)y+=10;
        }
        if(level>=Outskirts)
        {
            if(draw)GUI.Label(new Rect(4,y,bw,28),"Точки перемещения",head);y+=32;
            for(int i=0;i<RoomServices.Waypoints.Length;i++)
            {
                var w=RoomServices.Waypoints[i];
                if(level==Village&&!InVillage(w.pos))continue;
                if(draw&&RowButton(new Rect(0,y,bw,38),"◆ "+w.name,selectedWp==i,WpOn))SelectWaypoint(i);
                y+=42;
            }
            if(level==Outskirts){y+=8;if(draw)GUI.Label(new Rect(4,y,bw,28),"Замок",head);y+=32;}
        }
        else{if(draw)GUI.Label(new Rect(4,y,bw,28),"Помещения этажа",head);y+=32;}
        if(level!=Village)
            for(int i=0;i<CastleLocations.All.Count;i++)
            {
                var l=CastleLocations.All[i]; if(level!=Outskirts && l.level!=level)continue;
                if(draw&&RowButton(new Rect(0,y,bw,38),l.name,selected==i,RoomColor(l.name)))Select(i);
                y+=42;
            }
        return y+6;
    }

    GUIStyle rowStyle;
    bool RowButton(Rect r,string text,bool sel,Color accent)
    {
        bool hover=r.Contains(Event.current.mousePosition);
        Box(r,sel?Gold:new Color(.2f,.18f,.15f));
        Box(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),sel?new Color(.3f,.22f,.08f):hover?new Color(.12f,.13f,.18f):new Color(.07f,.08f,.12f));
        Box(new Rect(r.x+2,r.y+2,5,r.height-4),accent);
        if(rowStyle==null||rowStyle.fontSize!=small.fontSize)rowStyle=new GUIStyle(small){alignment=TextAnchor.MiddleLeft,wordWrap=false,clipping=TextClipping.Clip};
        GUI.Label(new Rect(r.x+14,r.y,r.width-18,r.height),text,rowStyle);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    void DrawPlan(Rect area,Rect world,int floor,bool names)
    {
        queue.Clear();taken.Clear();labels=names&&(floor<Outskirts||showLabels);
        if(floor==Village){DrawVillage(area,world,names);return;}
        if(floor>=Outskirts)MapArt.DrawAerial(area,world);
        else Parchment(area,world);
        if(floor==Outskirts)
        {
            if(names)Sites(area,world);
            WorldDot("Запретный лес",WorldBuilder.ForestCenter,area,world,Color.white,3);
            WorldDot("Озеро",WorldBuilder.LakeCenter,area,world,Color.white,3);
            if(!names||showMerlin)
                for(int i=0;i<Activities.MerlinSites.Length;i++)
                    WorldDot(Activities.I!=null&&Activities.I.merlin.Contains(i)?"Мерлин ✓":"Мерлин",Activities.MerlinSites[i],area,world,Merlin,4);
            if(!names||showActivities)
            {
                WorldDot("Снитч",Activities.SnitchStand,area,world,Activity);
                WorldDot("Квиддичный матч",Activities.MatchStand,area,world,Activity);
                WorldDot("Акцио-тир",AccioRange.Stand,area,world,Activity);
                WorldDot("Дементоры (ночью)",NightSpawns.DementorShore,area,world,new Color(.7f,.75f,.9f));
            }
            if(!names||showActivities)
            {
                if(Rides.Paddock!=Vector3.zero)WorldDot("Гиппогрифы",Rides.Paddock,area,world,new Color(.95f,.8f,.55f),2);
                if(Rides.CarLot.Count>0)WorldDot("Летающие машины",Rides.CarLot[0],area,world,new Color(.55f,.8f,1f),2);
            }
            Dot(WorldBuilder.ShadyPos,area,world,Dark);
            Dot(WorldBuilder.DarkCampPos,area,world,Dark);
            foreach(var v in LockedVault.All)Dot(v.transform.position,area,world,v.open?new Color(.55f,.55f,.55f):Vault);
        }
        foreach(var l in CastleLocations.All)
        {
            if(floor!=Outskirts && l.level!=floor)continue;
            if(floor==Outskirts && l.level!=0)continue;
            var a=Project(new Vector3(l.area.xMin,0,l.area.yMax),area,world);
            var b=Project(new Vector3(l.area.xMax,0,l.area.yMin),area,world);
            var r=Rect.MinMaxRect(a.x,a.y,b.x,b.y);
            bool sel=selected>=0&&CastleLocations.All[selected]==l;
            if(floor==Outskirts){taken.Add(r);continue;}
            var fill=RoomColor(l.name);
            Box(new Rect(r.x+3,r.y+4,r.width,r.height),new Color(0,0,0,.28f));
            Box(r,sel?new Color(1f,.85f,.4f):new Color(.3f,.2f,.09f));
            Box(new Rect(r.x+2,r.y+2,Mathf.Max(0,r.width-4),Mathf.Max(0,r.height-4)),sel?Color.Lerp(fill,Color.white,.35f):fill);
            if(names)
            {
                taken.Add(r);
                RoomLabel(r,l.name);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))Select(CastleLocations.All.IndexOf(l));
            }
        }
        if(names && floor==0)
        {
            foreach(var door in CastleDoor.All)
                if(door.transform.position.y>=0) WorldDot("Кухня [E]",door.transform.position,area,world);
            WorldDot("Лестница ↑",new Vector3(-17,0,32),area,world);
            foreach(var v in new[]{new Vector3(0,0,85),new Vector3(0,0,103),new Vector3(-5,0,119),new Vector3(5,0,119),new Vector3(-5,0,137),new Vector3(5,0,137)})
            {var point=Project(v,area,world);Box(new Rect(point.x-4,point.y-4,8,8),new Color(.65f,1,.65f));}
        }
        if(floor==Outskirts && names)Waypoints(area,world);
        FlushLabels(area);
        Markers(area,world,floor);
    }

    // Название комнаты целиком: переносы только между словами, шрифт уменьшается, пока текст не влезет.
    void RoomLabel(Rect r,string text)
    {
        var inner=new Rect(r.x+3,r.y+2,r.width-6,r.height-4);
        if(inner.width<12||inner.height<10)return;
        var words=text.Split(' ');
        int size=17;
        for(;size>8;size--)
        {
            roomTag.fontSize=size;
            bool ok=true;
            foreach(var w in words)if(roomTag.CalcSize(new GUIContent(w)).x>inner.width){ok=false;break;}
            if(ok&&roomTag.CalcHeight(new GUIContent(text),inner.width)<=inner.height)break;
        }
        roomTag.normal.textColor=new Color(.08f,.05f,.02f);
        GUI.Label(inner,text,roomTag);
    }

    // Хогсмид крупно: улица, дома, лавки с подписями, точки перемещения.
    void DrawVillage(Rect area,Rect world,bool names)
    {
        MapArt.DrawAerial(area,world);
        foreach(var n in NPC.All)
        {
            if(n==null||n.shopId==null||!InVillage(n.transform.position))continue;
            var ttl=ItemDB.Shops.TryGetValue(n.shopId,out var sh)?sh.title:n.displayName;
            bool dark=n.shopId=="shady";
            if(dark){Dot(n.home,area,world,Dark);continue;}
            WorldDot(ttl,n.home,area,world,new Color(1f,.85f,.4f),2);
        }
        if(Rides.CarLot.Count>0)WorldDot("Летающие машины",Rides.CarLot[0],area,world,new Color(.55f,.8f,1f),1);
        if(names)Waypoints(area,world);
        FlushLabels(area);
        Markers(area,world,Village);
    }

    void Waypoints(Rect area,Rect world)
    {
        for(int i=0;i<RoomServices.Waypoints.Length;i++)
        {
            var w=RoomServices.Waypoints[i];
            var v=Project(w.pos,area,world);
            if(!area.Contains(v))continue;
            bool sel=selectedWp==i;
            var r=new Rect(v.x-9,v.y-9,18,18);
            Box(new Rect(r.x-2,r.y-2,22,22),sel?Color.white:Color.black);
            Box(r,WpOn);
            Box(new Rect(r.x+5,r.y+5,8,8),new Color(.05f,.1f,.15f));
            taken.Add(new Rect(r.x-3,r.y-3,24,24));
            bool dark=i==1||i==2;
            if(labels||sel)queue.Add((dark?w.name+" · непростительные":w.name,v,dark?Dark:WpOn,sel?-1:0));
            if(GUI.Button(new Rect(v.x-15,v.y-15,30,30),GUIContent.none,GUIStyle.none))SelectWaypoint(i);
        }
    }

    void Markers(Rect area,Rect world,int floor)
    {
        bool outside=floor>=Outskirts;
        var p=GameManager.I.player.transform.position;
        // Место под подпись «Вы здесь» занято заранее, чтобы подписи поручений на неё не ложились.
        if(area.width>=300&&(outside||CastleLocations.Floor(p)==floor)){var pv=Project(p,area,world);taken.Add(new Rect(pv.x-50,pv.y-18,100,52));}
        if(area.width<300||showQuests)SideQuestMarkers(area,world,floor);
        if(outside || CastleLocations.Floor(p)==floor)
        {
            var v=Project(p,area,world);
            bool big=area.width>=300;
            MapArt.PlayerMarker(v,GameManager.I.player.transform.eulerAngles.y,big?1.15f:.75f,big,hereTag);
        }
        if(selectedPoint.HasValue&&outside)
        {var v=Project(selectedPoint.Value,area,world);Box(new Rect(v.x-8,v.y-8,16,16),Color.white);Box(new Rect(v.x-6,v.y-6,12,12),new Color(1f,.4f,.8f));}
        if(target.HasValue && !selectedPoint.HasValue && (outside || CastleLocations.Floor(target.Value)==floor))
        {var v=Project(target.Value,area,world);Box(new Rect(v.x-7,v.y-7,14,14),Color.black);Box(new Rect(v.x-5,v.y-5,10,10),Color.yellow);}
        // Значок цели текущего задания (сюжет — золотой, поручение в фокусе — голубой).
        var qt=QuestTarget(out var qTitle,out var qCol);
        int view=area.width<300?TabOf(p):floor,tt=qt.HasValue?TabOf(qt.Value):-9;
        if(qt.HasValue && (tt==view || tt>=Outskirts&&view>=Outskirts))
        {
            var v=Project(qt.Value,area,world);
            bool edge=!area.Contains(v);
            v=new Vector2(Mathf.Clamp(v.x,area.xMin+12,area.xMax-12),Mathf.Clamp(v.y,area.yMin+12,area.yMax-12));
            float pulse=1f+.18f*Mathf.Sin(Time.unscaledTime*5f);
            float r=(area.width<300?7:12)*pulse;
            Box(new Rect(v.x-r-2,v.y-r-2,2*r+4,2*r+4),Color.black);
            Box(new Rect(v.x-r,v.y-r,2*r,2*r),qCol);
            qTag.fontSize=area.width<300?11:17;
            qTag.normal.textColor=Color.black;
            GUI.Label(new Rect(v.x-r,v.y-r,2*r,2*r),"!",qTag);
            if(area.width>=300)
            {
                var lbl=(edge?"→ ":"")+"Задание: "+qTitle;
                qTag.fontSize=15;
                var sz=qTag.CalcSize(new GUIContent(lbl));
                var lr=new Rect(Mathf.Clamp(v.x-sz.x/2,area.xMin,area.xMax-sz.x-8),v.y-r-28,sz.x+8,24);
                if(lr.y<area.yMin+48)lr.y=v.y+r+4;
                Box(lr,new Color(0,0,0,.75f));qTag.normal.textColor=qCol;GUI.Label(lr,lbl,qTag);
            }
        }
    }

    void SideQuestMarkers(Rect area,Rect world,int floor)
    {
        var sq=SideQuests.I;if(sq==null)return;
        bool big=area.width>=300;
        foreach(var quest in sq.all)
        {
            // Выбранное поручение ниже рисуется как основная цель с пульсацией.
            if(quest==sq.tracked)continue;
            var pos=sq.Marker(quest);if(!pos.HasValue)continue;
            int tab=TabOf(pos.Value);
            if(tab!=floor&&!(tab>=Outskirts&&floor>=Outskirts))continue;
            var v=Project(pos.Value,area,world);if(!area.Contains(v))continue;
            float radius=big?11:6;
            var r=new Rect(v.x-radius,v.y-radius,radius*2,radius*2);
            Box(new Rect(r.x-2,r.y-2,r.width+4,r.height+4),Color.black);
            Color color=quest.state==SQState.Ready?new Color(.35f,1f,.5f):WpOn;
            Box(r,color);
            if(big)
            {
                qTag.fontSize=15;qTag.normal.textColor=Color.black;
                GUI.Label(r,quest.state==SQState.Available?"?":quest.state==SQState.Ready?"!":"◆",qTag);
                taken.Add(r);
                if(labels||selectedQuest==quest)queue.Add((quest.title+(quest.state==SQState.Ready?" — сдать":quest.state==SQState.Available?" — взять":""),v,color,selectedQuest==quest?-1:0));
                if(GUI.Button(new Rect(r.x-3,r.y-3,r.width+6,r.height+6),GUIContent.none,GUIStyle.none))SelectSideQuest(quest);
            }
        }
        if(big)FlushLabels(area);
    }

    bool labels = true;

    // Пергамент с сеткой 10 м для этажей замка.
    static void Parchment(Rect area,Rect world)
    {
        Box(area,new Color(.86f,.79f,.62f));
        var line=new Color(.55f,.45f,.3f,.22f);
        for(float x=Mathf.Ceil(world.xMin/10)*10;x<world.xMax;x+=10){var v=Project(new Vector3(x,0,0),area,world);Box(new Rect(v.x,area.y,1,area.height),line);}
        for(float z=Mathf.Ceil(world.yMin/10)*10;z<world.yMax;z+=10){var v=Project(new Vector3(0,0,z),area,world);Box(new Rect(area.x,v.y,area.width,1),line);}
        Box(new Rect(area.x,area.y,area.width,10),new Color(.45f,.32f,.15f,.18f));
        Box(new Rect(area.x,area.yMax-10,area.width,10),new Color(.45f,.32f,.15f,.18f));
    }

    // Свой цвет у каждой комнаты: мягкая палитра по имени.
    static Color RoomColor(string name)
    {
        int h=0;foreach(var ch in name)h=h*31+ch;
        float hue=(Mathf.Abs(h)%360)/360f;
        return Color.HSVToRGB(hue,.32f,.88f);
    }

    // Места глав III–VI: цветной круг по главе.
    static readonly (Vector3 pos,float r,Color col)[] SiteRings =
    {
        (WorldBuilder.PoacherCampPos,22,new Color(1f,.55f,.2f)),(WorldBuilder.MinePos,20,new Color(1f,.55f,.2f)),(WorldBuilder.GraveyardPos,14,new Color(1f,.55f,.2f)),(WorldBuilder.FortressPos,26,new Color(1f,.55f,.2f)),
        (QuestManager.Chapel,24,new Color(.75f,.45f,1f)),(QuestManager.Veil,24,new Color(.75f,.45f,1f)),
        (WorldBuilder.ManorPos,24,new Color(.45f,.85f,1f)),(WorldBuilder.QuarryPos,24,new Color(.45f,.85f,1f)),(WorldBuilder.IceCavePos,24,new Color(.45f,.85f,1f)),(WorldBuilder.PeakPos,24,new Color(.45f,.85f,1f)),
    };

    void Sites(Rect area,Rect world)
    {
        foreach(var s in SiteRings)DrawRing(s.pos,s.r,s.col,area,world);
        for(int i=0;i<WorldBuilder.ChroniclePositions.Length;i++)DrawRing(WorldBuilder.ChroniclePositions[i],26,WorldBuilder.ChronicleColors[i],area,world);
    }

    static void DrawRing(Vector3 pos,float radius,Color col,Rect area,Rect world)
    {
        var v=Project(pos,area,world);
        float r=Mathf.Max(8,radius/world.width*area.width);
        GUI.color=new Color(col.r,col.g,col.b,.85f);
        GUI.DrawTexture(new Rect(v.x-r,v.y-r,2*r,2*r),MapArt.Ring);
        GUI.color=Color.white;
    }

    // Куда вести игрока сейчас: поручение в фокусе или сюжет.
    public static Vector3? QuestTarget(out string title,out Color col)
    {
        title=null;col=new Color(1f,.83f,.3f);
        var sq=SideQuests.I;
        if(sq!=null&&sq.tracked!=null)
        {
            var m=sq.TrackedMarker();
            if(m.HasValue){title=sq.tracked.title;col=sq.tracked.state==SQState.Ready?new Color(.35f,1f,.5f):new Color(.45f,.85f,1f);return m;}
        }
        var q=QuestManager.I;
        if(q!=null&&q.hasMarker){title=q.title;return q.markerPos;}
        return null;
    }

    // На какой вкладке карты лежит точка.
    public static int TabOf(Vector3 p)
        => CastleLocations.Current(p)=="Окрестности Хогвартса"?(InVillage(p)?Village:Outskirts):CastleLocations.Floor(p);

    static readonly string[] TabNames={"подземелье","первый этаж","галерея","башня","окрестности","Хогсмид"};

    // Подписи ставятся после всех точек: каждая ищет свободное место вокруг своей точки (снизу, сверху, справа, слева).
    readonly System.Collections.Generic.List<(string text,Vector2 at,Color col,int prio)> queue=new();
    readonly System.Collections.Generic.List<Rect> taken=new();

    Vector2 Dot(Vector3 p,Rect area,Rect world,Color col)
    {var v=Project(p,area,world);var r=new Rect(v.x-5,v.y-5,10,10);Box(new Rect(r.x-2,r.y-2,14,14),new Color(0,0,0,.85f));Box(r,col);taken.Add(r);return v;}

    void WorldDot(string n,Vector3 p,Rect area,Rect world,Color? col=null,int prio=1)
    {var v=Dot(p,area,world,col??Color.yellow);if(labels)queue.Add((n,v,col.HasValue&&col.Value!=Color.white?Color.Lerp(col.Value,Color.white,.5f):Color.white,prio));}

    void FlushLabels(Rect area)
    {
        tag.fontSize=area.width<300?12:15;
        queue.Sort((a,b)=>a.prio.CompareTo(b.prio));
        // Баннер цели сверху и строка подсказки снизу — тоже занятые места.
        if(area.width>=300){taken.Add(new Rect(area.x,area.y,area.width*.6f,48));taken.Add(new Rect(area.x,area.yMax-34,area.width,34));}
        foreach(var (text,v,col,prio) in queue)
        {
            var size=tag.CalcSize(new GUIContent(text));float w=size.x+10,h=size.y+2;
            Vector2[] offs={new(-w/2,10),new(-w/2,-h-10),new(12,-h/2),new(-w-12,-h/2),new(-w/2,10+h),new(-w/2,-2*h-10),new(12,-h*1.5f),new(-w-12,h*0.5f)};
            Rect best=new Rect(v.x+offs[0].x,v.y+offs[0].y,w,h);float bestHit=float.MaxValue;
            foreach(var o in offs)
            {
                var r=new Rect(v.x+o.x,v.y+o.y,w,h);
                float hit=0;
                foreach(var t in taken)if(t.Overlaps(r)){var x=Rect.MinMaxRect(Mathf.Max(t.xMin,r.xMin),Mathf.Max(t.yMin,r.yMin),Mathf.Min(t.xMax,r.xMax),Mathf.Min(t.yMax,r.yMax));hit+=x.width*x.height;}
                if(r.xMin<area.xMin||r.xMax>area.xMax||r.yMin<area.yMin||r.yMax>area.yMax)hit+=w*h;
                if(hit<bestHit){bestHit=hit;best=r;if(hit<=0)break;}
            }
            // Если свободного места нет, второстепенная подпись пропускается, а не ложится поверх другой.
            if(area.width>=300&&prio>=0&&bestHit>w*h*(prio>=1?.08f:.12f))continue;
            taken.Add(best);
            Box(new Rect(best.x,best.y,best.width,best.height),new Color(0,0,0,.66f));
            tag.normal.textColor=col;GUI.Label(best,text,tag);
        }
        queue.Clear();
    }
}
