using UnityEngine;

namespace EuclidWar.Systems.Weapons
{
    [RequireComponent(typeof(Collider))]
    public class WeaponProjectile : MonoBehaviour
    {
        [SerializeField] private Rigidbody projectileBody;
        private WeaponDamageInfo damageInfo;
        private GameObject owner;
        private bool initialized;
        private bool resolved;

        private void Awake()
        {
            if (projectileBody == null) projectileBody = GetComponent<Rigidbody>();
        }

        public void Initialize(WeaponDamageInfo info, float speed, float lifetime, GameObject sourceOwner)
        {
            damageInfo = info;
            owner = sourceOwner;
            initialized = true;

            if (projectileBody != null)
                projectileBody.velocity = transform.forward * Mathf.Max(0.1f, speed);

            IgnoreOwnerCollisions();
            Destroy(gameObject, Mathf.Max(0.1f, lifetime));
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.collider == null) return;
            ContactPoint contact = collision.contactCount > 0 ? collision.GetContact(0) : new ContactPoint();
            ResolveHit(collision.collider, contact.point, contact.normal);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;
            Vector3 point = other.ClosestPoint(transform.position);
            Vector3 normal = (transform.position - point).normalized;
            ResolveHit(other, point, normal);
        }

        private void ResolveHit(Collider hitCollider, Vector3 point, Vector3 normal)
        {
            if (!initialized || resolved || hitCollider == null) return;
            if (owner != null && hitCollider.transform.root == owner.transform.root) return;

            resolved = true;
            damageInfo.point = point;
            damageInfo.normal = normal;
            damageInfo.direction = transform.forward;
            WeaponController.DeliverDamage(hitCollider, damageInfo);
            Destroy(gameObject);
        }

        private void IgnoreOwnerCollisions()
        {
            if (owner == null) return;
            Collider[] projectileColliders = GetComponentsInChildren<Collider>(true);
            Collider[] ownerColliders = owner.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < projectileColliders.Length; i++)
            {
                for (int j = 0; j < ownerColliders.Length; j++)
                {
                    Physics.IgnoreCollision(projectileColliders[i], ownerColliders[j], true);
                }
            }
        }
    }
}
