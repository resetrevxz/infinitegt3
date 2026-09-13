using UnityEngine;
namespace InfiniteGT {
public class GTTraffic : MonoBehaviour {
 public GTRoad road;public GTCar player;public double distance;public int direction=1;public float targetSpeed=19;float velocity;
 void FixedUpdate(){if(!road||!player)return;float desired=targetSpeed;Vector3 from=transform.position+Vector3.up*.6f+transform.forward*2.4f;if(Physics.SphereCast(from,.65f,transform.forward,out var hit,35,~0,QueryTriggerInteraction.Ignore)&&hit.rigidbody==player.body)desired=Mathf.Clamp((hit.distance-5)*.8f,0,targetSpeed);
 velocity=Mathf.MoveTowards(velocity,desired,Time.fixedDeltaTime*(desired<velocity?8:2));distance+=direction*velocity*Time.fixedDeltaTime;
 if(distance<road.RouteDistance-250||distance>road.RouteDistance+1500)distance=road.RouteDistance+1000+Mathf.Abs(GetHashCode()%400);
 transform.SetPositionAndRotation(road.Lane(distance,direction*1.55f)+Vector3.up*.05f,Quaternion.LookRotation(road.Tangent(distance)*direction));}
 public void Rebase(Vector3 delta){transform.position-=delta;}
}
}

