using UnityEngine;
using UnityEngine.InputSystem;

namespace InfiniteGT {
// Flap presentation follows brake/DRS input. GTCar owns the simplified
// corresponding aero forces; this is not a manufacturer-calibrated DRS model.
public sealed class GTRSFeatures : MonoBehaviour {
    public GTCar car;
    public Transform wingFlap;
    public Light[] headlights;
    public Renderer[] headlightSurfaces, tailSurfaces;
    public Renderer reverseSurface;
    public bool lightsOn = true, wingOpen;
    public float WingAngle { get; private set; }
    Quaternion wingRest;
    MaterialPropertyBlock properties;
    static readonly int Emission = Shader.PropertyToID("_EmissiveColor");

    void Awake() {
        wingRest = wingFlap ? wingFlap.localRotation : Quaternion.identity;
        properties = new MaterialPropertyBlock();
    }
    void Update() {
        if (car.driving && Time.timeScale > 0 && !car.externalInput) {
            var k = Keyboard.current; var g = Gamepad.current;
            if ((k != null && k.lKey.wasPressedThisFrame) || (g != null && g.dpad.left.wasPressedThisFrame)) lightsOn = !lightsOn;
            if ((k != null && k.fKey.wasPressedThisFrame) || (g != null && g.dpad.right.wasPressedThisFrame)) wingOpen = !wingOpen;
        }
        bool airbrake = car.driving && car.brake > .35f && car.speed > 40;
        float target = airbrake ? 38 : wingOpen ? -18 : 0;
        WingAngle = Mathf.MoveTowards(WingAngle, target, Time.deltaTime * 85);
        if (wingFlap) wingFlap.localRotation = wingRest * Quaternion.Euler(WingAngle, 0, 0);
        foreach (var light in headlights) if (light) light.enabled = lightsOn;
        SetEmission(headlightSurfaces, new Color(.75f,.88f,1) * (lightsOn ? 1200 : 0));
        SetEmission(tailSurfaces, new Color(1,.006f,.002f) * (car.brake > .05f ? 6000 : lightsOn ? 700 : 0));
        if (reverseSurface) {
            reverseSurface.GetPropertyBlock(properties);
            properties.SetColor(Emission, Color.white * (car.gear == 0 ? 2500 : 0));
            reverseSurface.SetPropertyBlock(properties);
        }
    }
    void SetEmission(Renderer[] surfaces, Color color) {
        foreach (var surface in surfaces) {
            if (!surface) continue;
            surface.GetPropertyBlock(properties); properties.SetColor(Emission, color); surface.SetPropertyBlock(properties);
        }
    }
}
}
