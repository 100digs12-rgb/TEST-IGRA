using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Abyss.Editor
{
    public static partial class Delivery
    {
        static partial void AddFactoryArt(List<GameObject> models)
        {
            string folder=Art+"Expedition";
            if(Directory.Exists(folder))
                models.AddRange(Directory.GetFiles(folder,"*.fbx").Where(p=>Path.GetFileNameWithoutExtension(p)!="StaffFire")
                    .OrderBy(p=>p).Select(Transfer));
        }
    }
}
