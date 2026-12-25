using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using Unity.Profiling;
using static System.Globalization.CultureInfo;

namespace SakuraMail
{
    // Воспроизведение включается только параметром -trial.
    public sealed class Trial : MonoBehaviour
    {
        public static readonly bool Active = Array.IndexOf(Environment.GetCommandLineArgs(), "-trial")>=0;
        const int Warm=160, Count=720;
        readonly FrameTiming[] timing = new FrameTiming[1];
        readonly Row[] frames=new Row[Count];
        struct Row
        {
            public double wall,cpu,gpu,logic;
            public long alloc,used,gc,draw,batches,mono;
            public int cell,left;
            public ulong stamp;
        }
        Kitten game;
        ProfilerRecorder used,draw,batches,gc;
        double startMs,sceneMs;
        int index=-Warm;
        string folder;
        bool picture;

        IEnumerator Start()
        {
            Application.runInBackground=true;
            game=GetComponent<Kitten>();
            string[] args=Environment.GetCommandLineArgs();
            folder=args[Array.IndexOf(args,"-trial")+1];
            Directory.CreateDirectory(folder);
            picture=Array.IndexOf(args,"-pictures")>=0;
            used=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Total Used Memory");
            gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
            draw=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");
            yield return new WaitForEndOfFrame();
            sceneMs=(Time.realtimeSinceStartupAsDouble-Launch.Started)*1000;
            startMs=(DateTime.UtcNow.Ticks-long.Parse(args[Array.IndexOf(args,"-trial")+2]))/1e4;
        }

        public static void Route(Kitten kitty,int frame)
        {
            if(frame==0)kitty.ResetLevel();
            if(frame==15 || frame==219 || frame==432)kitty.NextLetter();
            kitty.Advance(1f/60);
        }

        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Escape)) { Application.Quit(2);return; }
            if (index==Count)
            {
                WriteResults();
                index++;
                Application.Quit(game.Left==0?0:1);
                return;
            }
            if(index>Count)return;
            FrameTimingManager.CaptureFrameTimings();
            long before=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
            long t0=System.Diagnostics.Stopwatch.GetTimestamp();
            Route(game,index);
            double logic=(System.Diagnostics.Stopwatch.GetTimestamp()-t0)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            long after=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
            if(index>=0)
            {
                FrameTimingManager.GetLatestTimings(1,timing);
                var time=timing[0];
                frames[index]=new Row {
                    wall=Time.unscaledDeltaTime*1000.0,cpu=time.cpuFrameTime,gpu=time.gpuFrameTime,
                    stamp=time.frameStartTimestamp,logic=logic,alloc=after-before,
                    used=used.Valid?used.LastValue:-1,draw=draw.Valid?draw.LastValue:-1,
                    batches=batches.Valid?batches.LastValue:-1,gc=gc.Valid?gc.LastValue:-1,
                    mono=GC.GetTotalMemory(false),cell=game.Cell,left=game.Left
                };
                if(picture && (index==0||index==105||index==300||index==470||index==639))
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Frame"+index+".png"));
            }
            index++;
        }

        void WriteResults()
        {
            var csv=new StringBuilder("frame,wall,cpu,gpu,logic,heapDelta,used,gc,draw,batches,mono,cell,left,stamp\n");
            for (int i=0;i<Count;i++)
            {
                var r=frames[i];
                csv.AppendFormat(InvariantCulture,"{0},{1:F6},{2:F6},{3:F6},{4:F6},{5},{6},{7},{8},{9},{10},{11},{12},{13}\n",
                    i,r.wall,r.cpu,r.gpu,r.logic,r.alloc,r.used,r.gc,r.draw,r.batches,r.mono,r.cell,r.left,r.stamp);
            }
            File.WriteAllText(Path.Combine(folder,"frames.csv"),csv.ToString());
            File.WriteAllText(Path.Combine(folder,"run.txt"),string.Format(InvariantCulture,
                "StartMs={0:F4}\nSceneMs={1:F4}\nWon={2}\nResolution={3}x{4}\nDebug={5}\nTiming={6}\nUnity={7}\nCPU={8}\nGPU={9}\nAPI={10}\nOS={11}\n",
                startMs,sceneMs,game.Left==0 && game.crown.gameObject.activeSelf,Screen.width,Screen.height,Debug.isDebugBuild,
                FrameTimingManager.IsFeatureEnabled(),Application.unityVersion,SystemInfo.processorType,
                SystemInfo.graphicsDeviceName,SystemInfo.graphicsDeviceType,SystemInfo.operatingSystem));
        }
        void OnDestroy()
        {
            used.Dispose();gc.Dispose();draw.Dispose();batches.Dispose();
        }
    }
}
