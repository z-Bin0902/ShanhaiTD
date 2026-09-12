using UnityEngine;

namespace ShanhaiTD.Presentation
{
    /// <summary>One authored hierarchy supplies ground, UI, contact and projectile positions.</summary>
    public sealed class PresentationAnchors : MonoBehaviour
    {
        public Transform FeetAnchor { get; private set; }
        public Transform BodyHitAnchor { get; private set; }
        public Transform HeadAnchor { get; private set; }
        public Transform TowerBaseAnchor { get; private set; }
        public Transform OperatorAnchor { get; private set; }
        public Transform MuzzleAnchor { get; private set; }

        public static PresentationAnchors Unit(GameObject root, Transform visual, Transform head = null)
        {
            var anchors = root.AddComponent<PresentationAnchors>();
            anchors.FeetAnchor = Node(root.transform, "FeetAnchor", Vector3.zero);
            anchors.BodyHitAnchor = Node(visual ?? root.transform, "BodyHitAnchor", Vector3.up * 0.5f);
            anchors.HeadAnchor = Node(head ?? visual ?? root.transform, "HeadAnchor",
                head != null ? Vector3.zero : Vector3.up);
            return anchors;
        }

        public static PresentationAnchors Tower(GameObject root, TowerActionRig rig)
        {
            var anchors = root.AddComponent<PresentationAnchors>();
            anchors.TowerBaseAnchor = Node(root.transform, "TowerBaseAnchor", Vector3.zero);
            anchors.OperatorAnchor = rig?.OperatorAnchor;
            anchors.MuzzleAnchor = rig?.MuzzleAnchor;
            return anchors;
        }

        private static Transform Node(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }
    }
}
