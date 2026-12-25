using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace SakuraMail
{
    public sealed class Kitten : MonoBehaviour
    {
        public Camera lens;
        public Transform cat, head, tail, crown, paw, glitter, eyes;
        public Transform[] feet, letters;
        public BlossomWind wind;
        Transform[] paws, confetti;
        float yaw, pitch, zoom, turn, follow;
        bool close;
        V look;
        public Mode algorithm = Mode.Cached;
        public bool Testing { get; set; }
        public Action OnTick;
        public int Cell { get; private set; }
        public bool Moving => trip != null;
        public int Left { get; private set; }
        public int Requests { get; private set; }
        public bool LastHit => finder.Hit;
        public event Action<int> Collected;
        public static readonly int[] Targets = { 11, 78, 90 };
        const int Origin = 13;
        const float StepsPerSecond = 6.2f;
        Board map;
        Pathfinder finder;
        Route trip;
        int step, hovered, queued, burst, shown;
        float phase, clock, celebrate, born;
        V burstAt;
        AudioSource sound;
        AudioClip pop;
        public static V Center(int id) => new V(id%13-6, 0, 3.5f-id/13);

        // Луч камеры пересекает горизонтальную плоскость дорожки.
        public int Pick(Vector3 screen)
        {
            Ray ray = lens.ScreenPointToRay(screen);
            for(int i=0;i<letters.Length;i++)
            {
                if (!letters[i].gameObject.activeSelf) continue;
                Vector3 point = letters[i].position - ray.origin;
                if ((point - Vector3.Dot(point,ray.direction)*ray.direction).sqrMagnitude < .21f)
                    return Targets[i];
            }
            if(!new Plane(V.up,V.zero).Raycast(ray,out var distance))return -1;
            V p=ray.GetPoint(distance);
            int x=FloorToInt(6.5f+p.x),z=FloorToInt(4-p.z);
            return x>=0 && x<13 && z>=0 && z<8 ? z*13+x : -1;
        }
        Transform[] Pool(Transform sample,int count)
        {
            var copies=new Transform[count];
            for(int i=0;i<count;i++) copies[i]=Instantiate(sample,transform);
            return copies;
        }

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Trial.Active ? -1 : 60;
            map = Board.Garden();
            finder = new Pathfinder(map);
            finder.Prepare();
            paws=Pool(paw,map.Count);
            confetti=Pool(glitter,32);
            sound = gameObject.AddComponent<AudioSource>();
            var samples = new float[8200];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / 44100f;
                samples[i] = .19f * Sin(2200*t + 1800*t*t + 2900*t*t*t) * Min(1,t*340) * Exp(-25*t);
            }
            pop = AudioClip.Create("Pop", samples.Length, 1, 44100, false);
            pop.SetData(samples,0);
            Collected += Celebrate;
            if (Trial.Active) gameObject.AddComponent<Trial>();
            ResetLevel();
        }
        void OnDestroy()
        {
            Collected -= Celebrate;
            if (pop) Destroy(pop);
        }
        public void ResetLevel()
        {
            Cell = Origin;
            Left = letters.Length;
            trip = null;
            phase = clock = celebrate = 0;
            burst = Requests = 0;
            queued = hovered = -1;
            yaw=-12; pitch=46; zoom=1; follow=turn=0; close=false;
            crown.gameObject.SetActive(false);
            foreach (var b in letters) b.gameObject.SetActive(true);
            foreach (var s in confetti) s.gameObject.SetActive(false);
            ClearTrail();
            Animate();
            View();
        }
        void ClearTrail()
        {
            for (int i = 0; i < shown; ++i) paws[i].gameObject.SetActive(false);
            shown = 0;
        }
        void Trail(Route route)
        {
            ClearTrail();
            for (int i = 1; i <= route.Length; ++i)
            {
                V dir = Center(route[i]) - Center(route[i-1]);
                V offset = new V(-dir.z,0,dir.x) * (i%2 == 0 ? .075f : -.075f);
                var mark = paws[shown++];
                mark.SetPositionAndRotation(Center(route[i]) + offset + V.up*.013f, Quaternion.LookRotation(dir));
                mark.gameObject.SetActive(true);
            }
        }
        public void Preview(int cell)
        {
            // Пересчитываем подсказку лишь при переходе курсора в другую клетку.
            if (cell == hovered || Moving || Left == 0) return;
            hovered = cell;
            ClearTrail();
            if (!map.Open(cell) || cell == Cell) return;
            ++Requests;
            Trail(finder.Find(Cell, cell, algorithm));
        }

        public void Go(int cell)
        {
            if (!map.Open(cell) || Left == 0) return;
            if (Moving) { queued = cell; return; }
            if (cell == Cell) return;
            ++Requests;
            Route route = finder.Find(Cell, cell, algorithm);
            if (route.Length <= 0) return;
            trip = route;
            step = 0;
            phase = 0;
            hovered = -1;
            Trail(trip);
        }

        public void NextLetter()
        {
            if (Moving || Left == 0) return;
            for (int i = 0; i < letters.Length; ++i)
                if (letters[i].gameObject.activeSelf) { Go(Targets[i]); break; }
        }
        void Arrive()
        {
            Cell = trip[++step];
            paws[step-1].gameObject.SetActive(false);
            for (int i = 0; i < letters.Length; ++i)
            {
                if (Targets[i] != Cell || !letters[i].gameObject.activeSelf) continue;
                letters[i].gameObject.SetActive(false);
                --Left;
                Collected?.Invoke(Cell);
            }
            if (step == trip.Length || queued >= 0 || Left == 0)
            {
                trip = null;
                ClearTrail();
                phase = 0;
                int next = queued;
                queued = -1;
                if (next >= 0 && Left > 0) Go(next);
            }
        }
        void Celebrate(int cell)
        {
            born = clock;
            burstAt = Center(cell);
            burst = Left > 0 ? 10 : confetti.Length;
            for (int i=0; i<confetti.Length; ++i) confetti[i].gameObject.SetActive(i<burst);
            if (Left == 0) celebrate = clock;
            if (!Testing)
            {
                sound.pitch = Left == 0 ? 1.3f : 1;
                sound.PlayOneShot(pop);
            }
        }
        public void Advance(float dt)
        {
            clock += dt;
            if (Moving)
            {
                phase += dt * StepsPerSecond;
                while (Moving && phase >= 1)
                {
                    phase -= 1;
                    Arrive();
                }
            }
            Animate();
            wind.Move(clock);
            View();
        }

        void Animate()
        {
            V here=Center(Cell);
            float angle=0;
            if (Moving)
            {
                V to=Center(trip[step+1]);
                angle=-Sign(to.x-here.x)*57f;
                if (to.x==here.x) angle=to.z>here.z ? 145 : 0;
                here=V.Lerp(here,to,phase);
            }
            turn=LerpAngle(turn,angle,.19f);
            float win=clock-celebrate;
            float hop=Moving ? .117f*Sin(PI*phase) : .009f*(1+Sin(3*clock));
            float bounce=Left==0 ? Abs(Sin(win*7))*.31f*Exp(-win*1.3f) : 0;
            cat.SetPositionAndRotation(here+V.up*(hop+bounce),Quaternion.Euler(0,turn,0));
            head.localRotation=Quaternion.Euler(20+3*Sin(4*clock),0,4*Sin(3*clock));
            tail.localRotation=Quaternion.Euler(-17,24*Sin(clock*4),12*Sin(clock*2));
            eyes.localScale=new V(1,Repeat(clock,3.46f)>3.31f?.09f:1,1);
            for (int i=0;i<feet.Length;++i)
            {
                float stride=Moving?.081f*Sin(PI*phase+step*PI)*(i==1||i==2?-1:1):0;
                feet[i].localPosition=new V(i%2==0?-.143f:.143f,.09f,i<2?-.17f+stride:.17f+stride);
            }
            if(crown.gameObject.activeSelf != (Left==0))crown.gameObject.SetActive(Left==0);
            for(int i=0;i<letters.Length;i++)
            {
                V pos=Center(Targets[i])+V.up*(.49f+.065f*Sin(3*clock+2*i));
                letters[i].SetPositionAndRotation(pos,Quaternion.Euler(29,-9,7*Sin(clock*2+i)));
            }
            if (burst==0) return;
            float age=clock-born, life=Left==0?1.8f:.62f;
            for (int i=0;i<burst;i++)
            {
                var piece=confetti[i];
                if(age>=life){piece.gameObject.SetActive(false);continue;}
                float a=i*2.4f;
                V motion=new V(Cos(a)*1.36f,(Left==0?4.5f:2)+i%4*.32f,Sin(a)*1.36f);
                piece.position=burstAt+V.up*.45f + motion*age - V.up*(4*age*age);
                piece.localScale=V.one*(.117f+.036f*(i%3))*Sqrt(1-age/life);
                piece.rotation=Quaternion.Euler(156*age,62*i,112*age);
            }
            if (age>=life) burst=0;
        }
        public static void Place(Camera cam,float pitch,float yaw,V spot,float distance)
        {
            var rot=Quaternion.Euler(pitch,yaw,0);
            cam.transform.SetPositionAndRotation(spot-rot*V.forward*distance,rot);
        }
        void View()
        {
            float f=follow, y=yaw, p=pitch;
            if (Trial.Active || Testing)
            {
                // На всех запусках камера движется по одной траектории.
                float window=Clamp01((clock-.46f)*1.33f)*Clamp01((3.1f-clock)*1.33f);
                float end=Clamp01((clock-10.1f)*1.95f);
                f=SmoothStep(0,1,Max(window,end));
                p=Lerp(46,24,f);
                y=-12+Sin(clock*.65f)*12+25*end;
            }
            V target=V.Lerp(V.up*.20f,cat.position+V.up*.62f,f);
            float dist=Lerp(24.1f,7.15f,f)*zoom*Max(1f,1.72f/lens.aspect);
            Place(lens,p,y,target,dist);
        }
        void Update()
        {
            if (Testing) { OnTick?.Invoke(); return; }
            if (Trial.Active) return;
            if(Input.GetMouseButton(1))
            {
                yaw+=Input.GetAxis("Mouse X")*4;
                pitch=Clamp(pitch-Input.GetAxis("Mouse Y")*3,17,82);
            }
            if(Input.GetKeyDown(KeyCode.F)){close=!close;zoom=1;}
            zoom=Clamp(zoom-Input.mouseScrollDelta.y*.08f,.49f,1.4f);
            follow=MoveTowards(follow,close?1:0,2.5f*Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
            bool click = Input.GetMouseButtonDown(0), space = Input.GetKeyDown(KeyCode.Space);
            if (Input.GetKeyDown(KeyCode.R) || (Left==0 && (click || space) && clock-celebrate>.48f))
            { ResetLevel(); return; }
            int cell = Pick(Input.mousePosition);
            if (click) Go(cell);
            else if (space) NextLetter();
            else Preview(cell);
            Advance(Min(Time.deltaTime,.06f));
        }
    }
}
