using UnityEngine;

/// <summary>
/// Ballistic arrow projectile fired by the Wooden Bow.
/// Supports normal and venom-tipped arrows, damages wildlife/monsters, and drops recoverable arrows on miss.
/// </summary>
public class ArrowProjectile : MonoBehaviour
{
    public float speed = 36f;
    public float gravity = 9.8f;
    public float damage = 32f;
    public bool isPoisoned = false;
    public float maxLifetime = 6f;

    private Vector3 velocity;
    private Transform shooterRoot;
    private bool hasImpacted = false;
    private float lifeTimer = 0f;

    public void Launch(Vector3 direction, Transform ownerRoot, float dmg, bool poisoned)
    {
        shooterRoot = ownerRoot;
        damage = dmg;
        isPoisoned = poisoned;
        velocity = direction.normalized * speed;
        transform.rotation = Quaternion.LookRotation(velocity);
    }

    void Update()
    {
        lifeTimer += Time.deltaTime;
        if (lifeTimer >= maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (hasImpacted) return;

        Vector3 stepStart = transform.position;
        velocity += Vector3.down * (gravity * Time.deltaTime);
        Vector3 stepDelta = velocity * Time.deltaTime;
        float dist = stepDelta.magnitude;

        if (dist > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(velocity);
            RaycastHit[] hits = Physics.SphereCastAll(stepStart, 0.24f, stepDelta.normalized, dist, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;
                if (shooterRoot != null && hit.collider.transform.root == shooterRoot) continue;
                if (hit.collider.GetComponentInParent<WorldPickup>() != null) continue;
                if (WorldDropHelper.IsWaterCollider(hit.collider)) continue;

                // 1. Monster / Predator hit
                MonsterAI monster = hit.collider.GetComponentInParent<MonsterAI>();
                if (monster != null)
                {
                    float finalDmg = isPoisoned ? damage + 14f : damage;
                    monster.TakeDamage(finalDmg, velocity.normalized);
                    Destroy(gameObject);
                    return;
                }

                WildPredatorAI predator = hit.collider.GetComponentInParent<WildPredatorAI>();
                if (predator != null && !predator.isDead)
                {
                    float finalDmg = isPoisoned ? damage + 14f : damage;
                    predator.TakeDamage(finalDmg, velocity.normalized);
                    Destroy(gameObject);
                    return;
                }

                BiomeBirdAI bird = hit.collider.GetComponentInParent<BiomeBirdAI>();
                if (bird != null && !bird.isDead)
                {
                    bird.TakeHit(isPoisoned ? 2 : 1);
                    Destroy(gameObject);
                    return;
                }

                BiomeHazardCreatureAI biomeCreature = hit.collider.GetComponentInParent<BiomeHazardCreatureAI>();
                if (biomeCreature != null && !biomeCreature.isDead)
                {
                    float finalDmg = isPoisoned ? damage + 14f : damage;
                    biomeCreature.TakeDamage(finalDmg, velocity.normalized);
                    Destroy(gameObject);
                    return;
                }

                MissingBiomeCreatureAI missingCreature = hit.collider.GetComponentInParent<MissingBiomeCreatureAI>();
                if (missingCreature != null && !missingCreature.isDead)
                {
                    float finalDmg = isPoisoned ? damage + 14f : damage;
                    missingCreature.TakeDamage(finalDmg, velocity.normalized);
                    Destroy(gameObject);
                    return;
                }

                CaveMonsterAI caveMonster = hit.collider.GetComponentInParent<CaveMonsterAI>();
                if (caveMonster != null && !caveMonster.isDead)
                {
                    float finalDmg = isPoisoned ? damage + 14f : damage;
                    caveMonster.TakeDamage(finalDmg, velocity.normalized);
                    Destroy(gameObject);
                    return;
                }

                // 2. Chicken / Farm Livestock hit
                ChickenAI chicken = hit.collider.GetComponentInParent<ChickenAI>();
                if (chicken != null && !chicken.isDead)
                {
                    chicken.TakeHit(stepStart);
                    Destroy(gameObject);
                    return;
                }

                FarmAnimalAI livestock = hit.collider.GetComponentInParent<FarmAnimalAI>();
                if (livestock != null && !livestock.isDead)
                {
                    livestock.TakeHit(stepStart, isPoisoned ? 3 : 2);
                    Destroy(gameObject);
                    return;
                }

                // 3. Fish hit
                Fish fish = hit.collider.GetComponentInParent<Fish>();
                if (fish != null && !fish.isDead)
                {
                    fish.TakeHit();
                    Destroy(gameObject);
                    return;
                }

                if (hit.collider.isTrigger) continue;

                // Hit solid terrain or structure -> stick & optionally drop recoverable arrow
                hasImpacted = true;
                transform.position = hit.point;
                if (!isPoisoned && Random.value < 0.65f)
                {
                    ItemData arrowItem = AshboundAssetRegistry.GetItem("wooden_arrow");
                    if (arrowItem != null)
                    {
                        WorldDropHelper.SpawnDrop(arrowItem, 1, hit.point + Vector3.up * 0.1f, 0.15f);
                    }
                    Destroy(gameObject);
                }
                else
                {
                    Destroy(gameObject, 2.5f);
                }
                return;
            }
        }

        transform.position = stepStart + stepDelta;
    }
}
