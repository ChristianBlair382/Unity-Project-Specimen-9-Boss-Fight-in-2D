using System.Collections;
using System.Collections.Generic;
using UnityEngine;

enum orbState
{
    Shot = 0,
    Reflected = 1
}

public class VolleyOrb : MonoBehaviour
{
    [SerializeField] private orbState currentState = orbState.Shot;
    private Rigidbody2D rb;
    public float 
        movementSpeed,
        lifetime,
        reflectCount;
    [SerializeField] private GameObject 
        player,
        specimen9,
        explosionEffectPrefab,
        sparkEffectPrefab,
        barrierEffectPrefab;
    private Transform 
        playerPosition,
        specimen9Position;
    
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        player = GameObject.FindGameObjectWithTag("Player");
        playerPosition = player.transform;
        specimen9 = GameObject.FindGameObjectWithTag("Specimen9");
        specimen9Position = specimen9.transform;
        Vector2 direction = (playerPosition.position - transform.position).normalized;
        rb.AddForce(direction * movementSpeed, ForceMode2D.Impulse);
        reflectCount = 0;
    }

    void Update()
    {
        lifetime -= Time.deltaTime;
        if(lifetime <= 0.0f)
        {
            Destroy(gameObject);
        }
    }

    public void ReflectOrb()
    {
        reflectCount += 0.5f;
        Transform target = currentState == orbState.Shot ? specimen9Position : playerPosition;
        if (currentState == orbState.Shot)
        {
            currentState = orbState.Reflected;
        } else if (currentState == orbState.Reflected)
        {
            currentState = orbState.Shot;  
        }
        Vector2 direction = ((Vector2)target.position - rb.position).normalized;
        rb.velocity = direction * (movementSpeed + reflectCount);
        lifetime = 3.0f;
        Vector3 particleEffectPosition = new Vector3(transform.position.x, transform.position.y, transform.position.z - 1.0f);
        StartCoroutine(SpawnParticleEffect(sparkEffectPrefab, particleEffectPosition));
        SoundManager.Instance.PlaySfx("volley_orb_deflect");
    }
    private IEnumerator SpawnParticleEffect(GameObject prefab, Vector3 position)
    {
        // Spawn particle effect at the given position
        Instantiate(prefab, position, Quaternion.identity);
        yield return null;
    }

    private IEnumerator SpawnParticleEffectOnObject(GameObject prefab, Vector3 objPosition)
    {
        // Spawn particle effect on another object (e.g., enemy hit)
        Instantiate(prefab, objPosition, Quaternion.identity);
        yield return null;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            other.GetComponent<Player>().DamagePlayer(10);
        } else if (other.tag == "Specimen9" && currentState == orbState.Reflected)
        {
            if (!other.GetComponent<Specimen_9>().isStunned && other.GetComponent<Specimen_9>().reflectCount <= 0)
            {
                Vector3 particleEffectPosition = new Vector3(other.transform.position.x, other.transform.position.y, other.transform.position.z - 1.0f);
                StartCoroutine(SpawnParticleEffectOnObject(explosionEffectPrefab, particleEffectPosition));
                SoundManager.Instance.PlaySfx("explosion");
                other.GetComponent<Specimen_9>().DamageEnemy(2);
                other.GetComponent<Specimen_9>().Stun();
                Destroy(gameObject);
            } else
            {
                ReflectOrb();
                Vector3 particleEffectPosition = new Vector3(other.transform.position.x, other.transform.position.y, other.transform.position.z - 1.0f);
                StartCoroutine(SpawnParticleEffectOnObject(barrierEffectPrefab, particleEffectPosition));
                other.GetComponent<Specimen_9>().reflectCount -= 1;
            }
        }
    }
}
