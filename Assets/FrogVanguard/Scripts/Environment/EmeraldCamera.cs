using UnityEngine;
namespace EmeraldFalls
{
    public sealed class EmeraldCamera : MonoBehaviour
    {
        public Transform target;
        public Transform background;
        public Vector2 horizontalBounds = new Vector2(2, 77);
        public Vector2 verticalBounds = new Vector2(-6, 15);
        static EmeraldCamera instance;
        Vector3 initialCamera, initialBackground,followPosition,lastTarget;
        Camera view;
        SpriteRenderer backgroundVisual;
        float shake,lookAhead=3;
        void Awake(){instance=this;}
        void Start()
        {
            view = GetComponent<Camera>();
            initialCamera = transform.position; followPosition = initialCamera;
            if (background) { initialBackground = background.position; backgroundVisual = background.GetComponent<SpriteRenderer>(); }
            if (target) lastTarget = target.position;
        }
        public static void Shake(float strength){if(instance)instance.shake=Mathf.Max(instance.shake,strength);}
        void LateUpdate()
        {
            if (!target||Time.deltaTime<=0) return;
            var player=target.GetComponent<EmeraldPlayer>();
            float desiredLook=player?player.Facing*3f:3;
            lookAhead=Mathf.Lerp(lookAhead,desiredLook,1-Mathf.Exp(-3*Time.deltaTime));
            float x = Mathf.Clamp(target.position.x+lookAhead, horizontalBounds.x,horizontalBounds.y);
            float y = Mathf.Clamp(target.position.y+2.9f,verticalBounds.x,verticalBounds.y);
            Vector3 destination = new Vector3(x,y,-10);
            if(Vector3.Distance(lastTarget,target.position)>8)followPosition=destination;
            else followPosition=Vector3.Lerp(followPosition,destination,1-Mathf.Exp(-5*Time.deltaTime));
            lastTarget=target.position;shake=Mathf.MoveTowards(shake,0,Time.deltaTime*.8f);
            transform.position=followPosition+(Vector3)Random.insideUnitCircle*shake;
            if (background)
            {
                background.position = initialBackground + (followPosition-initialCamera)*0.94f;
                CoverViewport();
            }
        }
        void CoverViewport()
        {
            if (!view || !view.orthographic || !backgroundVisual || !backgroundVisual.sprite) return;
            float halfHeight = view.orthographicSize + .12f;
            float halfWidth = view.orthographicSize * view.aspect + .12f;
            Bounds bounds = backgroundVisual.bounds;
            float scale = Mathf.Max(1, halfWidth * 2 / Mathf.Max(.01f, bounds.size.x), halfHeight * 2 / Mathf.Max(.01f, bounds.size.y));
            if (scale > 1) { background.localScale *= scale; bounds = backgroundVisual.bounds; }
            Vector3 correction = Vector3.zero;
            float minX = transform.position.x - halfWidth, maxX = transform.position.x + halfWidth;
            float minY = transform.position.y - halfHeight, maxY = transform.position.y + halfHeight;
            if (bounds.min.x > minX) correction.x = minX - bounds.min.x;
            else if (bounds.max.x < maxX) correction.x = maxX - bounds.max.x;
            if (bounds.min.y > minY) correction.y = minY - bounds.min.y;
            else if (bounds.max.y < maxY) correction.y = maxY - bounds.max.y;
            background.position += correction;
        }
        void OnDestroy(){if(instance==this)instance=null;}
    }
}
