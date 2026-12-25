using UnityEngine;
using static UnityEngine.Mathf;
using UnityEngine.Profiling;

namespace SakuraMail
{
    public sealed class BlossomWind : MonoBehaviour
    {
        Transform[] petals;

        void Cache()
        {
            var parts = GetComponentsInChildren<MeshRenderer>();
            petals = new Transform[parts.Length];
            for (int i=0; i<parts.Length; ++i)
                petals[i] = parts[i].transform;
        }

        public void Move(float clock)
        {
            Profiler.BeginSample("Mail.Wind");
            if (petals == null) Cache();
            for (int i = 0; i < petals.Length; i++)
            {
                float p = clock + i*1.71f;
                float x = Repeat(7.3f*i + clock*.67f,22) - 11 + .32f*Sin(p);
                float z = Repeat(i*5.13f,15) - 7.5f + .24f*Cos(p);
                float y = 5.5f - Repeat(i*2.731f+clock*(.54f+i%7*.051f),6.6f);
                var pos = new Vector3(x,y,z);
                var rot = Quaternion.Euler(42*p, 15*i, 58*p);
                petals[i].SetPositionAndRotation(pos,rot);
            }
            Profiler.EndSample();
        }
    }
}
