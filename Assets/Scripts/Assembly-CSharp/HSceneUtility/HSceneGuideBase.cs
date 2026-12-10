using UnityEngine;
using UnityEngine.EventSystems;

namespace HSceneUtility
{
	public class HSceneGuideBase : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IEventSystemHandler
	{
		[SerializeField]
		protected Color colorNormal;

		[SerializeField]
		protected Color colorHighlighted;

		protected Renderer renderer;

		protected Collider collider;

		private bool m_Draw = true;

		public Material material
		{
			get
			{
				return (!renderer) ? null : renderer.material;
			}
		}

		public bool draw
		{
			get
			{
				return m_Draw;
			}
			set
			{
				if (m_Draw != value)
				{
					m_Draw = value;
					if ((bool)renderer)
					{
						renderer.enabled = m_Draw;
					}
					if ((bool)collider)
					{
						collider.enabled = m_Draw;
					}
				}
			}
		}

		protected Color colorNow
		{
			set
			{
				if ((bool)material)
				{
					material.color = value;
				}
			}
		}

		public bool isDrag { get; private set; }

		public HSceneGuideObject guideObject { get; set; }

		private KksMobileInput.GuideCameraLock cameraLock;

		protected Color ConvertColor(Color _color)
		{
			_color.r *= 0.75f;
			_color.g *= 0.75f;
			_color.b *= 0.75f;
			_color.a = 0.25f;
			return _color;
		}

		public void OnPointerEnter(PointerEventData eventData)
		{
			colorNow = colorHighlighted;
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			if (!isDrag)
			{
				colorNow = colorNormal;
			}
		}

		public virtual void OnBeginDrag(PointerEventData eventData)
		{
			BeginGuideInteraction();
		}

		public virtual void OnDrag(PointerEventData eventData)
		{
		}

		public virtual void OnEndDrag(PointerEventData eventData)
		{
			EndGuideInteraction();
			colorNow = colorNormal;
		}

		private void OnDisable()
		{
			EndGuideInteraction();
			colorNow = colorNormal;
		}

		private void OnDestroy()
		{
			EndGuideInteraction();
		}

		private void OnApplicationPause(bool paused)
		{
			if (paused)
			{
				EndGuideInteraction();
			}
		}

		protected void BeginGuideInteraction()
		{
			if (guideObject == null || guideObject.flags == null)
			{
				return;
			}
			isDrag = true;
			guideObject.isDrag = true;
			if (cameraLock == null)
			{
				cameraLock = new KksMobileInput.GuideCameraLock();
			}
			cameraLock.Acquire(guideObject.flags.ctrlCamera);
		}

		protected void EndGuideInteraction()
		{
			isDrag = false;
			if (guideObject != null)
			{
				guideObject.isDrag = false;
			}
			if (cameraLock != null)
			{
				cameraLock.Release();
				cameraLock = null;
			}
		}

		public virtual void Start()
		{
			renderer = base.gameObject.GetComponent<Renderer>();
			if (renderer == null)
			{
				renderer = base.gameObject.GetComponentInChildren<Renderer>();
			}
			collider = renderer.GetComponent<Collider>();
			colorNormal = ConvertColor(material.color);
			colorHighlighted = material.color;
			colorHighlighted.a = 0.75f;
			if ((bool)renderer)
			{
				renderer.enabled = m_Draw;
			}
			if ((bool)collider)
			{
				collider.enabled = m_Draw;
			}
			colorNow = colorNormal;
			isDrag = false;
		}
	}
}
