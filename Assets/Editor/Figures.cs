using UnityEngine;
using static SakuraMail.Clay;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace SakuraMail
{
    public static class Figures
    {
        public static void Cat(Kitten kit)
        {
            var cat=kit.cat=Group(kit.transform,"Momo",Kitten.Center(13));
            var face=kit.head=Group(cat,"Face",V.up*.792f);
            var eyes=kit.eyes=Group(face,"Eyes",new V(0,.002f,-.353f));
            Part(cat,"Pearl",Pale,new V(0,.325f,.034f),new V(.60f,.595f,.674f));
            Tube(cat,Rose,V.up*.505f,new V(.57f,.105f,.582f));
            Ball(cat,Gold,new V(0,.438f,-.294f),V.one*.135f);
            Ball(cat,Plum,new V(0,.426f,-.359f),new V(.05f,.024f,.012f));
            kit.tail=Group(cat,"Tail",new V(0,.245f,.239f));
            for(int i=0;i<7;i++)
                Ball(kit.tail,i>4?"FFB589":Pale,new V(.043f*i,i*i*.008f,.072f*i),V.one*.171f);
            Part(face,"Pearl",Pale,V.zero,new V(.927f,.78f,.791f));
            kit.feet=new Transform[4];
            for(int i=0;i<4;i++)
                kit.feet[i]=Ball(cat,Pale,new V(i%2==0?-.143f:.143f,.09f,i<2?-.17f:.17f),new V(.19f,.198f,.24f));
            for(int i=-1;i<=1;i+=2)
            {
                Part(face,"Cone",Pale,new V(.296f*i,.31f,0),new V(.349f,.42f,.292f),-i*23);
                Part(face,"Cone","FF879D",new V(.321f*i,.338f,-.067f),new V(.209f,.277f,.158f),-i*23);
                Part(eyes,"Pearl","442037",new V(i*.166f,.013f,-.006f),new V(.101f,.144f,.084f));
                Ball(eyes,"FFFFFF",new V(i*.166f-.012f,.038f,-.046f),V.one*.039f);
                Ball(face,"FF94AC",new V(.253f*i,-.073f,-.318f),new V(.144f,.067f,.044f)).localRotation=Quaternion.Euler(-9,-i*29,0);
                Ball(face,Plum,new V(.026f*i,-.077f,-.393f),new V(.075f,.019f,.019f),i*22);
                for(int j=0;j<2;j++)
                    Box(face,Wood,new V(i*.395f,-.026f-j*.07f,-.218f),new V(.223f,.016f,.021f),i*(8-17*j));
            }
            Ball(face,"A73955",new V(0,-.04f,-.40f),new V(.07f,.051f,.052f));
            var bow=Group(face,"Ribbon",new V(.305f,.246f,-.232f));
            bow.localRotation=Quaternion.Euler(-12,-18,-17);
            for(int j=-1;j<=1;j+=2)
                Part(bow,"Pearl",Rose,V.right*j*.109f,new V(.19f,.196f,.103f),-j*23);
            Ball(bow,Pink,new V(0,0,-.028f),V.one*.142f);
            var crown=kit.crown=Group(face,"Crown",new V(-.058f,.459f,0));
            crown.localRotation=Quaternion.Euler(-14,0,8);
            Tube(crown,Gold,V.zero,new V(.4f,.128f,.4f));
            for(int j=0;j<6;j++)
            {
                var n=new V(Sin(j*PI/3),0,Cos(j*PI/3))*.147f;
                Part(crown,"Cone",Gold,n+V.up*.094f,new V(.157f,.192f,.157f));
                Ball(crown,"FFE993",n+V.up*.2f,V.one*.065f);
            }
            Ball(crown,Rose,new V(0,0,-.19f),V.one*.087f);
            crown.gameObject.SetActive(false);
            face.localRotation=Quaternion.Euler(20,0,0);
        }
        public static void Mail(Kitten kit)
        {
            kit.letters=new Transform[3];
            for(int i=0;i<3;i++)
            {
                var m=kit.letters[i]=Group(kit.transform,"Letter "+(i+1),Kitten.Center(Kitten.Targets[i])+V.up*.49f);
                Box(m,Rose,V.zero,new V(.808f,.56f,.158f));
                Box(m,"FFF7DE",new V(0,0,-.039f),new V(.74f,.49f,.135f));
                for(int j=-1;j<=1;j+=2)
                {
                    Box(m,Rose,new V(.164f*j,.107f,-.112f),new V(.43f,.037f,.026f),31*j);
                    Ball(m,"EF235C",new V(.055f*j,-.014f,-.128f),new V(.165f,.255f,.098f),-36*j);
                }
                Ball(m,Gold,new V(.42f,.29f,0),new V(.082f,.21f,.07f));
                Ball(m,Gold,new V(.42f,.29f,0),new V(.18f,.073f,.065f));
                m.localRotation=Quaternion.Euler(29,-9,6);
            }
            kit.paw=Group(kit.transform,"Track",V.zero);
            Ball(kit.paw,Rose,V.zero,new V(.22f,.034f,.176f));
            for(int j=-1;j<=1;j++)
                Ball(kit.paw,Rose,new V(.098f*j,0,.153f-.028f*Abs(j)),new V(.079f,.037f,.09f));
            kit.glitter=Box(kit.transform,Gold,V.zero,V.one);
            kit.paw.gameObject.SetActive(false);
            kit.glitter.gameObject.SetActive(false);
        }
    }
}
