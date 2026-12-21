#if ABYSS_QA
using UnityEngine;
using Abyss.Core;
namespace Abyss
{
    public sealed partial class GameApp
    {
        void ItemBounds()
        {
            void Measure(Item item)
            {
                var piece=Stage.Item(item,null);
                var renderers=piece.shape.GetComponentsInChildren<MeshRenderer>();
                var bounds=renderers[0].bounds;
                foreach(var renderer in renderers)
                    if(renderer.GetComponent<MeshFilter>().sharedMesh.name!="Огонь в чаше")
                        bounds.Encapsulate(renderer.bounds);
                Debug.Log($"ABYSS Bounds {piece.shape.name}: {bounds.min:F3} ... {bounds.max:F3}");
                piece.root.SetActive(false);piece.Remove();
            }
            for(int j=-1;j<20;j++)
                Measure(new Item{kind=Kind.Staff,weapon=new WeaponInstance{school=(School)(j/4),rarity=j%4}});
            foreach(Kind kind in new[]{Kind.Toy,Kind.Soup,Kind.Potion,Kind.Relic,Kind.Soul})
                for(int j=0;j<(kind==Kind.Potion || kind==Kind.Soul?1:3);j++)Measure(new Item{kind=kind,variant=j});
        }
    }
}
#endif
