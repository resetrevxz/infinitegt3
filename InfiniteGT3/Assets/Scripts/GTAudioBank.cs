using UnityEngine;
namespace InfiniteGT {
[CreateAssetMenu(menuName="Infinite GT/Audio bank")]
public class GTAudioBank:ScriptableObject {
 public float[] rpm={1000,2000,3400,5000,6800,8700};
 public AudioClip[] load,coast;
 public AudioClip intake,wind,rolling,scrub,gravel,rain,shift,suspension,impact;
}
}
