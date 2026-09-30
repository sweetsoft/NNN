using System;
using UnityEngine;

namespace GameLib
{
	public class FollowTarget : MonoBehaviour
	{
		public Transform Target;
		public Vector3 Offset = new Vector3(0.0f, 0.0f, 0f);

        public Vector3 MovePow = Vector3.one;

        public bool LookAt;

        public bool FollowRotate;

        private void Start()
        {
            FixPosition();
        }

        Vector3 m_targetPos;

        private void LateUpdate()
		{

            if (null != Target)
			{
                if (this.LookAt)
                {
                    m_targetPos = Target.position + Offset;
                    var q = Quaternion.LookRotation(m_targetPos - this.transform.position);
                    this.transform.rotation = Quaternion.Lerp(this.transform.rotation, q, 25.0f * Time.deltaTime);

                    //              transform.LookAt(m_targetPos);
                    //                m_targetPos = Vector3.Lerp(this.transform.position, Target.position + Offset, 0.2f*Time.deltaTime);
                }

                if (FollowRotate)
                {
                    this.transform.rotation = Target.rotation;
                }
                
                var des = (Target.position + Offset) - transform.position;

                var x = transform.position.x;
                var y = transform.position.y;
                var z = transform.position.z;

                x += des.x * MovePow.x;
                y += des.y * MovePow.y;
                z += des.z * MovePow.z;

                transform.position = new Vector3(x, y, z);
            }
        }

        // 目標座標に移動
        public void FixPosition()
        {
            if (null != Target)
            {
                if (MovePow.magnitude > 0.0f)
                {
                    transform.position = Target.position + Offset;

                    m_targetPos = Target.position + Offset;
                }
            }
        }
    }
}
