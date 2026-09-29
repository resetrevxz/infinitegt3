using UnityEngine;
using UnityEngine.Rendering;

namespace InfiniteGT {
// Reusable visual module for the portion of one POI overlapping one road chunk.
// Concrete kits own their meshes/props and update them when taken from the pool.
public abstract class GTPOIKit : MonoBehaviour {
    public Volume localVolume;
    internal GameObject prefabKey;
    public GTPOISpan Span { get; private set; }
    public int ChunkIndex { get; private set; }

    public void Place(GTRoad road,GTPOISpan span,int chunkIndex){
        Span=span;ChunkIndex=chunkIndex;gameObject.SetActive(true);
        Build(road,span,chunkIndex);
    }
    protected abstract void Build(GTRoad road,GTPOISpan span,int chunkIndex);
    public virtual void SetBlend(float weight){if(localVolume)localVolume.weight=weight;}
    public virtual void Release(){if(localVolume)localVolume.weight=0;gameObject.SetActive(false);Span=null;}
}

// Inspector-editable definitions can be force-previewed before their final kit exists.
public sealed class GTPOIPlaceholderKit : GTPOIKit {
    protected override void Build(GTRoad road,GTPOISpan span,int chunkIndex){}
}
}
