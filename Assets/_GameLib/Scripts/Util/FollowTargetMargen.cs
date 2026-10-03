using UnityEngine;
using System.Collections;

namespace Tensura
{
	public enum _TARGET_MODE_
	{
		TARGET_FOLLOW = 1,
		TARGET_GOTO,
	}

	public class FollowTargetMargen : MonoBehaviour
	{
		public Transform Target;


		//	public float XMargin = 0.0f;
		//	public float YMargin = 0.0f;

			//	public float MarginTop = 0.0f;
			//	public float MarginBottom = 0.0f;
			//	public float MarginLeft = 0.0f;
			//	public float MarginRight = 0.0f;

		public Vector3 MinMargin;
		public Vector3 MaxMargin;

		public Vector3 Offset;

		public float MinMoveSpeed;
		public float MaxMoveTime;
		private float m_MovingSpeed;

		private _TARGET_MODE_ m_TargetMode = _TARGET_MODE_.TARGET_FOLLOW;


		Vector3	m_TargetPosOld;

		//	private Vector3	m_OldTargetPos;

		// Use this for initialization
		void Start()
		{
//			transform.position = Target.transform.position + this.Offset;
		}

		// Update is called once per frame
		void Update()
		{
		}

		private void LateUpdate()
		{
			if (null == Target)
				return;

			if (m_TargetMode == _TARGET_MODE_.TARGET_FOLLOW)
			{
				FollowTarget();
			}
			else if (m_TargetMode == _TARGET_MODE_.TARGET_GOTO)
			{
				GotoTarget();
			}

			m_TargetPosOld = Target.position;
		}


		public void OnDrawGizmosSelected()
		{
			//		Gizmos.color = Color.red;
			//
			//		Vector3 v0 = new Vector3( -this.MarginLeft, 0.0f, this.MarginTop );
			//		Vector3 v1 = new Vector3( this.MarginRight, 0.0f, this.MarginTop );
			//		Vector3 v2 = new Vector3( this.MarginRight, 0.0f, -this.MarginBottom );
			//		Vector3 v3 = new Vector3( -this.MarginLeft, 0.0f, -this.MarginBottom );

			//		Vector3 tv0 =  transform.TransformPoint( v0 );
			//		Vector3 tv1 =  transform.TransformPoint( v1 );
			//		Vector3 tv2 =  transform.TransformPoint( v2 );
			//		Vector3 tv3 =  transform.TransformPoint( v3 );

			//		Gizmos.DrawLine( tv0, tv1 );
			//		Gizmos.DrawLine( tv1, tv2 );
			//		Gizmos.DrawLine( tv2, tv3 );
			//		Gizmos.DrawLine( tv3, tv0 );


//			if (null == Target)
//				return;
//			FollowTarget();

		//			Vector3 center = transform.position + (this.MinMargin + this.MaxMargin) / 2.0f;
		//			Vector3 center = Target.position + (this.MinMargin + this.MaxMargin) / 2.0f;
			Vector3 center = this.transform.position - Offset;
			Vector3 size = this.MaxMargin - this.MinMargin;
			Gizmos.color = Color.green;
			Gizmos.DrawWireCube(center, size);
		}

		/**
		 * 目標をフォローする
		 */
		public void FollowTarget()
		{
			if (null == Target)
				return;

			Vector3 targetPos = Target.position;
			Vector3 pos = transform.position - Offset;

			pos = ArrangeVec(pos, targetPos, targetPos - m_TargetPosOld);
			//pos = targetPos;

			pos = pos + Offset;

			this.transform.position = pos;
		}

		/**
		 * 指定ターゲットへ行く
		 */
		public void GotoTarget()
		{
			Vector3 targetPos = Target.position;
			Vector3 pos = transform.position;
			pos = ArrangeVec(pos, targetPos, targetPos - m_TargetPosOld);

			Vector3 distanceVec = pos - transform.position;
			Vector3 newPos;
			if (Vector3.Distance(pos, transform.position) < m_MovingSpeed)
			{
				newPos = pos;
			}
			else
			{
				newPos = Vector3.Normalize(distanceVec) * m_MovingSpeed + transform.position;
			}
			transform.position = newPos;
		}

		/**
		 * 目標へ行く時の速度を設定
		 */
		public void SetMovingSpeed()
		{
			Vector3 targetPos = Target.position;
			Vector3 pos = transform.position;
			pos = ArrangeVec(pos, targetPos, targetPos - m_TargetPosOld);


			float distance = Vector3.Distance(pos, transform.position);
			float speed = distance / MaxMoveTime * Time.deltaTime;
			if (speed < MinMoveSpeed)
			{
				speed = MinMoveSpeed;
			}

			m_MovingSpeed = speed;
		}

		/**
		 * ターゲットを設定
		 */
		public void SetTarget(Transform trans)
		{
			Target = trans;
		}

		public void SetTargetMode(_TARGET_MODE_ mode)
		{
			m_TargetMode = mode;
		}

		/**
		 * ターゲットを到着するかどうかの判定
		 */
		public bool IsGetTarget()
		{
			Vector3 targetPos = Target.position;
			Vector3 pos = transform.position;
			pos = ArrangeVec(pos, targetPos, targetPos - m_TargetPosOld);
			int distance = (int)Vector3.Distance(pos, transform.position);
			if (distance < m_MovingSpeed)
			{
				return true;
			}
			else
			{
				return false;
			}
		}

		/**
		 * 目標座標を処理
		 */
		public Vector3 ArrangeVec(Vector3 pos, Vector3 targetPos, Vector3 velocity)
		{
			if (velocity.x > 0.0f)
			{
				if (pos.x < (targetPos.x - this.MaxMargin.x))
				{
					pos.x = targetPos.x - this.MaxMargin.x;
				}
			}
			else if (velocity.x < 0.0f)
			{
				if (pos.x > (targetPos.x - this.MinMargin.x))
				{
					pos.x = targetPos.x - this.MinMargin.x;
				}
			}

			if (velocity.y > 0.0f)
			{
				if (pos.y < (targetPos.y - this.MaxMargin.y))
				{
					pos.y = targetPos.y - this.MaxMargin.y;
				}
			}
			else if (velocity.y < 0.0f)
			{
				if (pos.y > (targetPos.y - this.MinMargin.y))
				{
					pos.y = targetPos.y - this.MinMargin.y;
				}
			}

			if (velocity.z > 0.0f)
			{
				if (pos.z < (targetPos.z - this.MaxMargin.z))
				{
					pos.z = targetPos.z - this.MaxMargin.z;
				}
			}
			else if (velocity.z < 0.0f)
			{
				if (pos.z > (targetPos.z - this.MinMargin.z))
				{
					pos.z = targetPos.z - this.MinMargin.z;
				}
			}

			return pos;
		}

	}
}