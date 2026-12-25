using UnityEngine;
using static SakuraMail.Clay;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace SakuraMail
{
    public static class Island
    {
        static void Lantern(Transform root,V p,float size)
        {
            var t=Group(root,"Paper lantern",p);
            t.localScale=V.one*size;
            Tube(t,Plum,V.up*.07f,new V(.49f,.14f,.49f));
            Tube(t,Wood,V.up*.42f,new V(.14f,.71f,.14f));
            Tube(t,Berry,V.up*.72f,new V(.48f,.12f,.48f));
            Part(t,"Pearl","FFCE80",V.up*1.015f,new V(.474f,.574f,.474f));
            Tube(t,"FF875E",V.up*1.015f,new V(.50f,.031f,.50f));
            Part(t,"Cone",Berry,V.up*1.402f,new V(.756f,.269f,.756f));
            Ball(t,Gold,V.up*1.551f,V.one*.137f);
        }
        static void Tree(Transform root,V p,float size,float side)
        {
            var t=Group(root,"Sakura",p);
            t.localScale=V.one*size;
            Ball(t,"81728A",V.down*.12f,new V(2.2f,.83f,1.82f));
            Ball(t,Leaf,V.up*.118f,new V(2,.51f,1.672f));
            V fork=new V(.22f*side,1.45f,0);
            Branch(t,V.zero,fork,.414f,Wood);
            for(int i=0;i<5;i++)
            {
                float a=i*2.47f;
                V offset=new V(Cos(a)*1.028f,2.56f+Sin(i*2.2f)*.42f,Sin(a)*.86f);
                Branch(t,fork-V.up*.163f,offset,.218f,Wood);
                for(int j=0;j<7;j++)
                {
                    var n=new V(.548f*Cos(j*2.4f),.24f*Sin(j*1.23f),.598f*Sin(j*2.4f));
                    Ball(t,j%3==0?"FFA4BE":j%3==1?"FA6490":"FF82A5",offset+n,new V(1.13f,1.13f,1.14f));
                }
                Ball(t,"FFC8D3",offset+V.up*.54f,new V(1.28f,.85f,1.21f));
            }
            Ball(t,"FF9FC6",new V(0,3.097f,0),new V(2.38f,1.64f,2.133f));
        }
        static void Flower(Transform root,V p,string c,float scale)
        {
            var t=Group(root,"Blossom",p);
            t.localScale=V.one*scale;
            for(int i=0;i<5;i++)
            {
                float a=72*i;
                var b=Ball(t,c,new V(.204f*Sin(a*Deg2Rad),.118f,.204f*Cos(a*Deg2Rad)),new V(.297f,.29f,.413f));
                b.localRotation=Quaternion.Euler(-19,a,0);
            }
            Ball(t,Gold,V.up*.217f,V.one*.25f);
        }

        public static void Stage(Texture2D water)
        {
            var root=Group(null,"Island",V.zero);
            var lake=Part(root,"Lake","FFFDFE",V.down*.665f,new V(39,1,39));
            var mat=lake.GetComponent<MeshRenderer>().sharedMaterial;
            mat.mainTexture=water;
            UnityEditor.EditorUtility.SetDirty(mat);
            Box(root,Wood,V.down*.521f,new V(14.5f,.693f,9.42f));
            Box(root,Gold,V.down*.417f,new V(14.56f,.09f,9.49f));
            Box(root,Berry,V.down*.249f,new V(14.67f,.216f,9.57f));
            Box(root,"E38499",V.down*.128f,new V(14.52f,.195f,9.42f));
            var map=Board.Garden();
            for(int i=0;i<map.Count;i++)
            {
                V p=Kitten.Center(i);
                Box(root,i%2==0?"FFF0D8":"FFDFC6",p-V.up*.068f,new V(.993f,.136f,.993f));
                if(map.Open(i))continue;
                Tube(root,"558876",p+V.up*.103f,new V(.815f,.21f,.815f));
                Ball(root,"75B68A",p+V.up*.215f,new V(.94f,.353f,.94f));
                Flower(root,p+V.up*.31f,i%4==0?"FFC1C0":i%4==1?"F76393":"FF93B2",1);
            }
            for(int j=-1;j<=1;j+=2)
            {
                for(int i=-3;i<=3;i++)
                {
                    Box(root,"AF3955",new V(i*1.99f,.072f,4.31f*j),new V(.118f,.32f,.126f));
                    Ball(root,Gold,new V(i*1.99f,.273f,4.31f*j),V.one*.16f);
                }
                Box(root,Rose,new V(0,.131f,4.31f*j),new V(12.13f,.092f,.097f));
                Box(root,Rose,new V(j*6.86f,.131f,0),new V(.104f,.107f,8.08f));
                for(int i=-1;i<=1;i++)
                    Lantern(root,new V(6.86f*j,0,3.86f*i),.939f);
                Tree(root,new V(7.93f*j,-.51f,4.892f),1.29f,j);
                Tree(root,new V(8.74f*j,-.51f,-.757f),.95f,j);
                for(int i=0;i<7;i++)
                {
                    V p=new V(j*(2.81f+i*1.15f),-.64f,-5.6f-.473f*Cos(i*2.4f));
                    Tube(root,"76B09B",p,new V(1.08f,.108f,.938f));
                    if(i%2==0)Flower(root,p+V.up*.05f,"FFE7CC",.88f);
                }
            }
            for(int i=-2;i<=2;i++)Tree(root,new V(i*3.74f,-.49f,7.883f+.475f*i%2),1.117f,i>0?1:-1);
            var gate=Group(root,"Torii",new V(0,-.654f,5.247f));
            for(int i=-1;i<=1;i+=2)
            {
                V x=V.right*1.46f*i;
                Tube(gate,Rose,x+V.up*1.76f,new V(.31f,3.53f,.31f));
                Tube(gate,Plum,x+V.up*.524f,new V(.365f,1.04f,.365f));
                Tube(gate,Gold,x+V.up*1.048f,new V(.39f,.101f,.39f));
                Lantern(gate,x*.657f+V.up*1.48f,.768f);
            }
            Box(gate,Rose,V.up*2.725f,new V(4.19f,.202f,.293f));
            Box(gate,Rose,V.up*3.293f,new V(4.79f,.318f,.522f));
            Box(gate,Plum,V.up*3.548f,new V(5.19f,.234f,.799f));
            Box(gate,Gold,new V(0,3.038f,-.184f),new V(.52f,.695f,.118f));
            FlowerOnGate(gate);
            Scenery.Bake(root,lake);
        }
        static void FlowerOnGate(Transform gate)
        {
            var flower=Group(gate,"Gate badge",new V(0,3.03f,-.257f));
            flower.localRotation=Quaternion.Euler(-90,0,0);
            Flower(flower,V.zero,Rose,.59f);
        }
    }
}
