using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using UnityEditorInternal;
using UnityEditor.Profiling;
using UnityEngine.Profiling;
using Unity.Profiling.Memory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SakuraMail
{
    [InitializeOnLoad]
    public static class Audit
    {
        const string Key="SakuraMail.Check";
        static Kitten kit;
        static Camera cam;
        static RenderTexture rt;
        static double start;
        static int tick, recorded, hits;
        static string folder="Captures";
        static bool waiting,done;
        static Audit()
        {
            if(!SessionState.GetBool(Key,false))return;
            EditorApplication.playModeStateChanged+=State;
            start=EditorApplication.timeSinceStartup;
            EditorApplication.update+=Timeout;
        }
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Batch mode required");
            double at=EditorApplication.timeSinceStartup+2;
            EditorApplication.update+=Begin;
            void Begin()
            {
                if(EditorApplication.timeSinceStartup<at || EditorApplication.isCompiling || EditorApplication.isUpdating)return;
                EditorApplication.update-=Begin;
                EditorSceneManager.OpenScene(Campus.Stage);
                SessionState.SetBool(Key,true);
                EditorApplication.EnterPlaymode();
            }
        }
        static void Timeout()
        {
            if(EditorApplication.timeSinceStartup-start>200) Fail(new TimeoutException());
        }
        static void Fail(Exception e)
        {
            Debug.LogException(e);EditorApplication.Exit(1);
        }
        static void State(PlayModeStateChange change)
        {
            if(change!=PlayModeStateChange.EnteredPlayMode)return;
            try
            {
                SessionState.SetBool(Key,false);
                folder=Path.GetFullPath("Captures");
                Directory.CreateDirectory(folder);
                cam=UnityEngine.Object.FindFirstObjectByType<Camera>();
                cam.enabled=false;
                rt=new RenderTexture(1280,720,24);
                rt.Create();
                cam.targetTexture=rt;
                kit=UnityEngine.Object.FindFirstObjectByType<Kitten>();
                for(int i=0;i<kit.letters.Length;i++)
                {
                    var xy=cam.WorldToScreenPoint(kit.letters[i].position);
                    if(kit.Pick(xy)!=Kitten.Targets[i]) throw new Exception("3D picking failed");
                }
                Debug.Log("MAIL PICK OK");
                kit.Testing=true;
                kit.OnTick=Tick;
                kit.Collected+=cell=>hits++;
                QualitySettings.vSyncCount=0;
                Application.targetFrameRate=-1;
                ProfilerDriver.profileEditor=false;
                ProfilerDriver.enabled=false;
                ProfilerDriver.SetAreaEnabled(ProfilerArea.Memory,true);
                ProfilerDriver.SetAreaEnabled(ProfilerArea.Rendering,true);
                ProfilerDriver.SetAreaEnabled(ProfilerArea.GPU,true);
            }
            catch(Exception e){Fail(e);}
        }

        static void Tick()
        {
            try
            {
                if(waiting || done)return;
                if(tick==32)
                {
                    ProfilerDriver.ClearAllFrames();
                    ProfilerDriver.enabled=true;
                }
                Trial.Route(kit,tick-40);
                cam.Render();
                if(tick==160)
                {
                    ProfilerDriver.enabled=false;
                    Save();
                }
                if(tick==175)
                {
                    waiting=true;
                    MemoryProfiler.TakeSnapshot(Path.Combine(folder,"mem.snap"),Snapshot,CaptureFlags.NativeObjects);
                }
                if(tick==760)
                {
                    if(kit.Left!=0 || hits!=3 || !kit.crown.gameObject.activeSelf)throw new Exception("Route");
                    kit.ResetLevel();
                    if(kit.Left!=3 || kit.crown.gameObject.activeSelf)throw new Exception("Reset");
                    File.WriteAllText(Path.Combine(folder,"Check.txt"),"3D picking, 3 letters, finish and reset OK");
                    Debug.Log("MAIL VERIFIED");
                    done=true;
                    EditorApplication.Exit(0);
                }
                tick++;
            }
            catch(Exception e){Fail(e);}
        }

        static long Counter(RawFrameDataView f,string name)
        {
            int id=f.GetMarkerId(name);
            return id<0?-1:f.GetCounterValueAsLong(id);
        }
        static void Save()
        {
            int lo=ProfilerDriver.firstFrameIndex,hi=ProfilerDriver.lastFrameIndex;
            if(lo<0 || hi-lo<50)throw new Exception("No profile "+lo+" "+hi);
            ProfilerDriver.SaveProfile(Path.Combine(folder,"Session.data"));
            var csv=new StringBuilder("frame,ms,gpuMs,windMs,GCAlloc,used,draw,batches,textureBytes\n");
            for(int i=lo;i<=hi;i++)
            using(var f=ProfilerDriver.GetRawFrameDataView(i,0))
            {
                if(!f.valid)continue;
                float wind=0;
                int marker=f.GetMarkerId("Mail.Wind");
                for(int j=0;j<f.sampleCount;j++)
                    if(f.GetSampleMarkerId(j)==marker)wind+=f.GetSampleTimeMs(j);
                if(wind<=0)continue;
                csv.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                    "{0},{1:F6},{2:F6},{3:F6},{4},{5},{6},{7},{8}\n",
                    i+1,f.frameTimeMs,f.frameGpuTimeMs,wind,Counter(f,"GC Allocated In Frame"),
                    Counter(f,"Total Used Memory"),Counter(f,"Draw Calls Count"),
                    Counter(f,"Batches Count"),Counter(f,"Texture Memory"));
                recorded++;
            }
            File.WriteAllText(Path.Combine(folder,"Profiler.csv"),csv.ToString());
            Debug.Log("MAIL PROFILE "+recorded);
            try { Analyzer(lo+1,hi+1); }
            catch(Exception e){ Debug.LogWarning("MAIL ANALYZER "+e); }
        }

        const BindingFlags Flags=(BindingFlags)62;
        static Type Kind(string name) => AppDomain.CurrentDomain.GetAssemblies()
            .Select(a=>a.GetType(name)).First(t=>t!=null);
        static object New(Type t,params object[] a) => Activator.CreateInstance(t,Flags & ~BindingFlags.Static,null,a,null);
        static object Data(object parent,string name) => parent.GetType().GetField(name,Flags).GetValue(parent);

        // Экспорт из установленных версий пакетов Unity.
        static void Analyzer(int from,int to)
        {
            const string ns="UnityEditor.Performance.ProfileAnalyzer.";
            object progress=New(Kind(ns+"ProgressBarDisplay"));
            object window=New(Kind(ns+"ProfilerWindowInterface"),progress);
            object data=window.GetType().GetMethod("PullFromProfiler",Flags).Invoke(window,new object[]{from,to});
            data.GetType().GetMethod("Save",Flags).Invoke(null,new object[]{Path.Combine(folder,"Session.pdata"),data});
            Debug.Log("MAIL ANALYZED");
        }
        public static void Export() => Snapshot(Path.GetFullPath("Captures/mem.snap"),true);
        static void Snapshot(string path,bool success)
        {
            try
            {
                if(!success)throw new Exception("Memory Profiler failed");
                const string ns="Unity.MemoryProfiler.Editor.";
                object reader=New(Kind(ns+"Format.QueriedSnapshot.FileReader"));
                var state=reader.GetType().GetMethod("Open",Flags).Invoke(reader,new object[]{path});
                Debug.Log("MAIL SNAP "+state);
                var snap=New(Kind(ns+"CachedSnapshot"),reader);
                var steps=(System.Collections.IEnumerator)snap.GetType().GetMethod("PostProcess",Flags).Invoke(snap,new object[]{false});
                while(steps.MoveNext()) {}
                var objects=Data(snap,"NativeObjects");
                var names=(string[])Data(objects,"ObjectName");
                var types=(string[])Data(Data(snap,"NativeTypes"),"TypeName");
                var sizes=((IEnumerable<ulong>)Data(objects,"Size")).ToArray();
                var kinds=((IEnumerable<int>)Data(objects,"NativeTypeArrayIndex")).ToArray();
                var csv=new StringBuilder("class,instances,bytes\n");
                var textures=new StringBuilder("name,bytes\n");
                foreach(var g in Enumerable.Range(0,names.Length).GroupBy(i=>types[kinds[i]]))
                    csv.AppendLine(g.Key+","+g.Count()+","+g.Sum(i=>(long)sizes[i]));
                var assets=new HashSet<string>(Directory.GetFiles("Assets/Art","*.png").Select(x=>Path.GetFileNameWithoutExtension(x)));
                for(int i=0;i<names.Length;i++)
                    if(types[kinds[i]]=="Texture2D" && (assets.Contains(names[i])||names[i].Contains("Postal")))
                        textures.AppendLine(names[i]+","+sizes[i]);
                File.WriteAllText(Path.Combine(folder,"Memory.csv"),csv.ToString());
                File.WriteAllText(Path.Combine(folder,"Textures.csv"),textures.ToString());
                ((IDisposable)snap).Dispose();
                Debug.Log("MAIL MEMORY "+names.Length);
            }
            catch(Exception e){Debug.LogWarning("MAIL SNAP ERROR "+e);}
            waiting=false;
        }
    }
}
