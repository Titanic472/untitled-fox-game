using UnityEngine;
using System.Collections;

namespace Game031
{
    public class MovingPlatform : MonoBehaviour
    {
        [Range(0.01f, 15.0f)][SerializeField] private float moveRange = 1.0f;
        [Range(0.01f, 15.0f)][SerializeField] private float moveSpeed = 0.2f;

        private float startPositionX;
        private bool isMovingRight = false;

        void Awake(){
            startPositionX = this.transform.position.x;
        }


        void Update(){
            if(isMovingRight){
                if(transform.position.x < startPositionX + moveRange)
                    MoveRight();
                else
                    isMovingRight = false;
            }
            else{
                if(transform.position.x > startPositionX - moveRange)
                    MoveLeft();
                else
                    isMovingRight = true;
            }

        }


        void MoveRight(){
            transform.Translate(moveSpeed * Time.deltaTime, 0.0f, 0.0f, Space.World);
        }

        void MoveLeft(){
            transform.Translate(-moveSpeed * Time.deltaTime, 0.0f, 0.0f, Space.World);
        }
    }
}
