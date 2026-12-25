using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace SakuraMail
{
    // Одна сетка каждого типа, материалы разделяются между повторяющимися деталями.
    public static class Clay
    {
        public const string Pale="FFF3DF", Pink="FF72A2", Rose="DB3763", Berry="83224B",
            Plum="4D213F", Gold="FFBD50", Wood="803C50", Leaf="438578";
        static Dictionary<string,Material> colors=new Dictionary<string,Material>();
        static Dictionary<string,Mesh> models=new Dictionary<string,Mesh>();

        public static Transform Group(Transform parent,string name,V position)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition=position;
            return t;
        }
        public static Material Paint(string hex)
        {
            if(colors.TryGetValue(hex,out var paint))return paint;
            string path="Assets/Models/Tint"+hex+".mat";
            paint=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!paint)
            {
                paint=new Material(Shader.Find("Garden/Porcelain"));
                ColorUtility.TryParseHtmlString("#"+hex,out var color);
                paint.color=color;
                AssetDatabase.CreateAsset(paint,path);
            }
            colors.Add(hex,paint);
            return paint;
        }
        static Mesh Shape(string type)
        {
            if(models.TryGetValue(type,out var mesh))return mesh;
            string path="Assets/Models/"+type+".asset";
            mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)
            {
                mesh=new Mesh();
                var vert=new List<V>();var norms=new List<V>();
                var uv=new List<Vector2>();var tri=new List<int>();
                void Add(V p,V n,float x,float y)
                { vert.Add(p);norms.Add(n);uv.Add(new Vector2(x,y)); }
                void Patch(int offset,int cols,int rows)
                {
                    for(int j=0;j<rows;j++)for(int i=0;i<cols;i++)
                    {
                        int a=offset+j*(cols+1)+i,b=a+cols+1;
                        tri.Add(a);tri.Add(b);tri.Add(a+1);
                        tri.Add(b);tri.Add(b+1);tri.Add(a+1);
                    }
                }
                if(type=="Slab")
                {
                    V[] axes={V.right,V.up,V.forward,-V.right,-V.up,-V.forward};
                    foreach(var face in axes)
                    {
                        V h=Abs(face.y)>.8f?V.right:V.up;
                        V u=V.Cross(face,h);
                        int k=vert.Count;
                        float[] f={-.5f,-.456f,-.38f,.38f,.456f,.5f};
                        for(int j=0;j<6;j++)for(int i=0;i<6;i++)
                        {
                            V p=face*.5f+u*f[i]+h*f[j];
                            V inner=new V(Clamp(p.x,-.38f,.38f),Clamp(p.y,-.38f,.38f),Clamp(p.z,-.38f,.38f));
                            var norm=(p-inner).normalized;
                            Add(inner+norm*.12f,norm,f[i]+.5f,f[j]+.5f);
                        }
                        Patch(k,5,5);
                    }
                }
                else if(type=="Lake")
                {
                    for(int j=0;j<2;j++)for(int i=0;i<2;i++)
                        Add(new V(i-.5f,0,j-.5f),V.up,i,j);
                    Patch(0,1,1);
                }
                else
                {
                    bool round=type=="Pearl"||type=="Bud";
                    int lon=type=="Pearl"?24:type=="Bud"?10:16,lat=type=="Pearl"?16:type=="Bud"?7:5;
                    for(int j=0;j<=lat;j++)
                    for(int i=0;i<=lon;i++)
                    {
                        float a=i*2*PI/lon, t=(float)j/lat, b=(t-.5f)*PI;
                        V outwards=new V(Cos(a),0,Sin(a));
                        if(round)
                        {
                            V n=Cos(b)*outwards+Sin(b)*V.up;
                            Add(n*.5f,n,(float)i/lon,t);
                        }
                        else
                        {
                            float r=j==0||j==5?0:j==1||j==4?.42f:.5f;
                            float y=j<2?-.5f:j>3?.5f:j==2?-.43f:.43f;
                            if(type=="Cone" && j>=3) r*=.09f;
                            V n=j<2?V.down:j>3?V.up:(outwards+(type=="Cone"?V.up*.48f:V.zero)).normalized;
                            Add(r*outwards+V.up*y,n,(float)i/lon,t);
                        }
                    }
                    Patch(0,lon,lat);
                }
                mesh.SetVertices(vert);mesh.SetNormals(norms);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
                mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);
            }
            models.Add(type,mesh);return mesh;
        }
        public static Transform Part(Transform t,string model,string color,V p,V size,float tilt=0)
        {
            var a=Group(t,model,p);a.localScale=size;
            a.localRotation=Quaternion.Euler(0,0,tilt);
            a.gameObject.AddComponent<MeshFilter>().sharedMesh=Shape(model);
            var renderer=a.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Paint(color);
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return a;
        }
        public static Transform Ball(Transform t,string c,V p,V dim,float angle=0)
            =>Part(t,"Bud",c,p,dim,angle);
        public static Transform Box(Transform t,string c,V p,V dim,float angle=0)
            =>Part(t,"Slab",c,p,dim,angle);
        public static Transform Tube(Transform t,string c,V p,V dim,float angle=0)
            =>Part(t,"Tube",c,p,dim,angle);
        public static void Branch(Transform t,V a,V b,float w,string c)
        { Tube(t,c,(a+b)/2,new V(w,(b-a).magnitude,w)).up=b-a; }
    }
}
