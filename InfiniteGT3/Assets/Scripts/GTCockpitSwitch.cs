using UnityEngine;

namespace InfiniteGT {
public sealed class GTCockpitSwitch : MonoBehaviour {
    public enum Action { DriveMode, Suspension, Differential, Assists, Traction, Stability, ABS, LaneGuide, LeftSignal, RightSignal, Hazard, Headlights, Aero }
    public Action action;
}
}
