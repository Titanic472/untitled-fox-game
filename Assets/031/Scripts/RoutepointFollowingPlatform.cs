using UnityEngine;
using System.Collections;

namespace Game031
{
    public class RoutepointFollowingPlatform : MonoBehaviour
    {
        [SerializeField] private GameObject[] routepointArray;
        [Range(0.01f, 15.0f)][SerializeField] private float moveSpeed = 2.2f;
        int currentRoutepoint = 0;

        void Update(){
            float distance = Vector2.Distance(transform.position, routepointArray[currentRoutepoint].transform.position);
            if(distance < Mathf.Epsilon){
                currentRoutepoint = (currentRoutepoint + 1) % routepointArray.Length;
            }
            transform.position = Vector2.MoveTowards(transform.position, routepointArray[currentRoutepoint].transform.position, moveSpeed * Time.deltaTime);
            
        }

    }
}
