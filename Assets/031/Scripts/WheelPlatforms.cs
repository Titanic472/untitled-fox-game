using UnityEngine;
using System.Collections;

namespace Game031
{
    public class WheelPlatforms : MonoBehaviour
    {
        [SerializeField] private GameObject platformPrefab;
        [Range(0.01f, 15.0f)][SerializeField] private float moveSpeed = 0.2f;
        [Range(0.01f, 15.0f)][SerializeField] private float radius = 0.2f;
        private const int PLATFORMS_NUM = 10;
        private GameObject[] platformsArray;
        private Vector3[] positions;
        private int currentRoutepoint;
        
        void Awake(){
            platformsArray = new GameObject[PLATFORMS_NUM];
            positions = new Vector3[PLATFORMS_NUM];

            float angleStep = Mathf.PI * 2f / PLATFORMS_NUM;

            for(int i = 0; i < PLATFORMS_NUM; ++i){
                float angle = i * angleStep;
                float x = Mathf.Cos(angle) * radius;
                float y = Mathf.Sin(angle) * radius;
                positions[i] = transform.position + new Vector3(x, y, 0f);
                platformsArray [i] = Instantiate(platformPrefab, positions[i], Quaternion.identity);
            }
        }


         void Update(){
            float distance = Vector2.Distance(platformsArray[0].transform.position, positions[currentRoutepoint]);
            if(distance < Mathf.Epsilon){
                currentRoutepoint = (currentRoutepoint + 1) % PLATFORMS_NUM;
            }
            for(int i = 0; i < PLATFORMS_NUM; ++i){
                platformsArray[i].transform.position = Vector2.MoveTowards(
                        platformsArray[i].transform.position, 
                        positions[(currentRoutepoint + i) % PLATFORMS_NUM], 
                        moveSpeed * Time.deltaTime
                    );
            }
            
            
        }

    }
}
