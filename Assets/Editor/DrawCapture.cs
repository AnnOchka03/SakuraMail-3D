using System;
using System.IO;
using System.Linq;
using UnityEditorInternal;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace SakuraMail
{
    public static class DrawCapture
    {
        static Type tool;
        const BindingFlags Flags=(BindingFlags)62;
        static int tick;
        static double ready;
        static Camera cam;
        static EditorWindow game;
        static object Call(string name,params object[] args) => tool.GetMethod(name,Flags).Invoke(null,args);

        public static void Run()
        {
            if (File.Exists("Captures/mem.snap")) Audit.Export();
            EditorSceneManager.OpenScene(Campus.Stage);
            cam=UnityEngine.Object.FindFirstObjectByType<Camera>();
            tool=typeof(Editor).Assembly.GetType("UnityEditorInternal.FrameDebuggerInternal.FrameDebuggerUtility");
            if(tool==null)throw new Exception("Frame debugger type");
            if(!Application.isBatchMode)
            {
                game=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
                game.Focus();
                var fd=typeof(Editor).Assembly.GetTypes().First(t=>t.Name=="FrameDebuggerWindow");
                var debugger=EditorWindow.GetWindow(fd);
                debugger.Show();
                game.Focus();
            }
            else cam.targetTexture=new RenderTexture(1280,720,24);
            ready=EditorApplication.timeSinceStartup+4;
            EditorApplication.update+=Capture;
        }
        static void Capture()
        {
            try
            {
                if(EditorApplication.timeSinceStartup<ready)return;
                tick++;
                if(tick<24)return;
                if(tick==24)
                {
                    Debug.Log("MAIL SUPPORTED "+Call("get_locallySupported"));
                    var win=Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(x=>x.GetType().Name=="FrameDebuggerWindow");
                    var method=win?.GetType().GetMethod("EnableFrameDebugger",Flags,null,Type.EmptyTypes,null);
                    Debug.Log("MAIL ENABLE "+method+" "+ProfilerDriver.connectedProfiler);
                    if(method!=null)method.Invoke(win,null);
                    else Call("SetEnabled",true,ProfilerDriver.connectedProfiler);
                }
                if(game)game.Repaint();else cam.Render();
                if(tick>32)
                {
                    var events=(Array)Call("GetFrameEvents");
                    if(events.Length==0 && EditorApplication.timeSinceStartup<ready+8)return;
                    var log=new StringBuilder("event,kind,path\n");
                    int i=0;
                    foreach(var ev in events)
                    {
                        var kind=ev.GetType().GetField("m_Type",Flags).GetValue(ev);
                        var name=Call("GetFrameEventInfoName",i);
                        log.AppendLine((++i)+","+kind+","+name);
                    }
                    Directory.CreateDirectory("Captures");
                    File.WriteAllText("Captures/Draw.csv",log.ToString());
                    Call("SetEnabled",false,0);
                    Debug.Log("MAIL FRAME "+i);
                    EditorApplication.update-=Capture;
                    EditorApplication.Exit(i>0?0:1);
                }
            }
            catch(Exception e){ Debug.LogException(e);EditorApplication.Exit(1); }
        }
    }
}
