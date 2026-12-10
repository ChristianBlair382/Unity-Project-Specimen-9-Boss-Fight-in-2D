using System.Collections;
using System.Collections.Generic;
using UnityEngine;

enum InteractionState
{
    Waiting = 0,
    Attacking = 1,
    Stunned = 2
}

enum WellnessState
{
    Vulnerable = 0,
    Invulnerable = 1,
    Dead = 2
}

public class Specimen_9 : MonoBehaviour
{
    private InteractionState currentState = InteractionState.Waiting;
    private WellnessState currentWellness = WellnessState.Invulnerable;
    public int 
        HP = 60, 
        maxHP = 60,
        reflectCount = 0;
    private int numOfIFlashes = 10;
    
    [SerializeField] private float 
        stateTimer = 0f,
        stunTimer = 0f,
        waitDuration = 3f,
        stunDuration = 8f,
        transitionDuration = 1f,
        leftBound = -10f,
        rightBound = 10f;
    public bool isStunned = false;
    // Unity Components
    private Animator animator;
    private Rigidbody rb;
    private BoxCollider2D bc;
    private SpriteRenderer spriteRend;
    public Game gameInstance;
    private Vector3 ParticleEffectOrientationTransform;
    [SerializeField] private GameObject 
        player,
        volleyOrbPrefab,
        minionPrefab,
        bodyPillarPrefab,
        handWavePrefab,
        ceilingProjectilePrefab,
        explosionParticleEffectPrefab,
        chunkExplosionPrefab,
        volleyWindupPrefab;
    
    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody>();
        bc = GetComponent<BoxCollider2D>();
        spriteRend = GetComponent<SpriteRenderer>();
        player = GameObject.FindGameObjectWithTag("Player");
        gameInstance = GameObject.Find("Game_Manager").GetComponent<Game>();
        stateTimer = waitDuration;
        if(PlayerPrefs.GetInt("HardModeEnabled") == 1)
        {
            HP = HP * 3;
            maxHP = maxHP * 3;
            reflectCount = 3;
        }
    }

    void Update()
    {
        if(gameInstance.state != gameState.OVER)
        {
            if (currentState == InteractionState.Stunned)
            {
                stunTimer -= Time.deltaTime;
                animator.SetFloat("stun_timer", stunTimer);
                if (stunTimer <= 0)
                {
                    StartCoroutine(RecoveryTransition(transitionDuration));
                    bc.size = new Vector2(.35f, 1f);
                    bc.offset = new Vector2(-0.01f, .029f);
                    currentState = InteractionState.Waiting;
                }
            } else if (currentWellness == WellnessState.Dead)
            {
                stunTimer = 1;
                return;
            } else
            {
                PerformAttackSequence();
                FlipTowardsPlayer();
                animator.SetFloat("stun_timer", stunTimer);
            }
        }
        ParticleEffectOrientationTransform = new Vector3(transform.position.x + Random.Range(-0.5f, 0.5f), transform.position.y + Random.Range(-0.5f, 0.5f), transform.position.z - 1.0f);
    }
    private void FlipTowardsPlayer()
    {
        if(player.transform.position.x < transform.position.x)
        {
            transform.localScale = new Vector3(2, 2, 1);
        } else
        {
            transform.localScale = new Vector3(-2, 2, 1);
        }
    }
    private IEnumerator AttackCycle()
    {
        // The attack cycle will follow this sequence of attacks
        yield return new WaitForSeconds(1.0f);
        if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
        float randomX = Random.Range(leftBound, rightBound);
        yield return StartCoroutine(LerpToPosition(new Vector3(randomX, 1.5f, transform.position.z), transitionDuration));
        if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
        
        yield return new WaitForSeconds(1.0f);
        if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
        
        // IF HARD MODE IS ENABLED, PERFORM A DIFFERENT SET OF ATTACKS
        if(PlayerPrefs.GetInt("HardModeEnabled") == 1)
        {
            yield return StartCoroutine(PerformAttack(5));
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;

            yield return new WaitForSeconds(4.0f);
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;

            yield return StartCoroutine(PerformAttack(6));
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;

            yield return new WaitForSeconds(3.0f);
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;

            yield return StartCoroutine(PerformAttack(7));
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;

            yield return new WaitForSeconds(3.0f);
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;

            yield return StartCoroutine(PerformAttack(8));
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;

            yield return new WaitForSeconds(2.0f);
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;

            while(GameObject.FindGameObjectsWithTag("Minion").Length > 0)
            {
                if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
                
                if(HP <= maxHP / 2) //If HP is below half, perform hand wave attacks while waiting
                {
                    yield return StartCoroutine(PerformAttack(4));
                    if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
                    
                    yield return new WaitForSeconds(4.0f);
                    if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
                }
                yield return null;
            }

            yield return new WaitForSeconds(2.0f);
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;

            // After minions are defeated, enable volley attack windup particle effects for a few seconds before performing the volley attack
            Instantiate(volleyWindupPrefab, new Vector3(transform.position.x, transform.position.y, transform.position.z - 1.0f), Quaternion.identity);
            StartCoroutine(PlayVolleyWindupSFX());
            yield return new WaitForSeconds(5.0f);
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
            
            // Perform volley attack
            yield return StartCoroutine(PerformAttack(9));
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;

            // Wait until all minions are dead before resuming attack cycle
            while(GameObject.FindGameObjectsWithTag("VolleyOrb").Length > 0)
            {
                if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
                yield return null;
            }

            if(PlayerPrefs.GetInt("HardModeEnabled") == 1)
            {
                if(HP <= maxHP / 2)
                {
                    reflectCount = 5;
                } else {
                    reflectCount = 3;
                }
            } 
        } else {
            // Perform a random number of ceiling drop attacks
            for(int i = 0; i < Random.Range(1, 4); i++)
            {
                yield return StartCoroutine(PerformAttack(1));
                if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
                
                yield return new WaitForSeconds(5.0f);
                if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
            }
            
            // Perform body pillar attacks
            yield return StartCoroutine(PerformAttack(2));
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
            
            yield return new WaitForSeconds(6.0f);
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
            
            // Summon minions
            yield return StartCoroutine(PerformAttack(8));
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
            
            yield return new WaitForSeconds(5.0f);
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
            
            // Wait until all minions are dead before resuming attack cycle
            while(GameObject.FindGameObjectsWithTag("Minion").Length > 0)
            {
                if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
                
                if(HP <= maxHP / 2) //If HP is below half, perform hand wave attacks while waiting
                {
                    yield return StartCoroutine(PerformAttack(4));
                    if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
                    
                    yield return new WaitForSeconds(5.0f);
                    if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
                }
                yield return null;
            }
            
            // After minions are defeated, enable volley attack windup particle effects for a few seconds before performing the volley attack
            Instantiate(volleyWindupPrefab, new Vector3(transform.position.x, transform.position.y, transform.position.z - 1.0f), Quaternion.identity);
            StartCoroutine(PlayVolleyWindupSFX());
            yield return new WaitForSeconds(5.0f);
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
            
            // Perform volley attack
            yield return StartCoroutine(PerformAttack(0));
            if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
        }
        // After completing the attack sequence, return to waiting state
        yield return new WaitForSeconds(5.0f);
        if (currentState == InteractionState.Stunned || gameInstance.state == gameState.OVER ) yield break;
        
        currentState = InteractionState.Waiting;
    }
    private void PerformAttackSequence()
    {
        if (currentState == InteractionState.Waiting)
        {
            currentState = InteractionState.Attacking;
            //When attack phase starts, perform a series of attacks in a specific pattern
            StartCoroutine(AttackCycle());
        }
    }

    private IEnumerator PerformAttack(int attackType)
    {
        switch (attackType)
        {
            case 0:
                yield return StartCoroutine(VolleyAttack());
                break;
            case 1:
                yield return StartCoroutine(CeilingDropAttack());
                break;
            case 2:
                yield return StartCoroutine(BodyPillarAttack());
                break;
            case 3:
                if(HP <= maxHP / 2) // If HP is below half, summon more minions
                {
                    yield return StartCoroutine(SummonMinionsAttack(5));
                } else
                {
                    yield return StartCoroutine(SummonMinionsAttack(3));
                }
                break;
            case 4:
                yield return StartCoroutine(HandWaveAttack());
                break;
            // HARD MODE ATTACKS
            case 5:
                yield return StartCoroutine(SweepingCeilingDropAttack());
                break;
            case 6:
                yield return StartCoroutine(PulsingHandWaveAttack());
                break;
            case 7:
                yield return StartCoroutine(BodyPillarTrapAttack());
                break;
            case 8:
                yield return StartCoroutine(MinionTrapAttack(5));
                break;
            case 9:
                yield return StartCoroutine(DeadManVolleyAttack());
                break;
        }
    }
    // Normal Attack Types
    private IEnumerator VolleyAttack()
    {
        //Create a series of volley orbs that move towards the player
        //During windup, instantiate particle effects to indicate attack
        yield return new WaitForSeconds(2f);
        for (int i = 0; i < 3; i++)
        {
            Instantiate(volleyOrbPrefab, transform.position, Quaternion.identity);
            SoundManager.Instance.PlaySfx("specimen9_shoot_volley");
            yield return new WaitForSeconds(0.5f);
        }
    }
    private IEnumerator CeilingDropAttack()
    {
        //Create ceiling projectiles that drop down towards the player
        //Will spawn within a random range above the player
        float projectileSpawnX;
        int numberOfProjectiles = Random.Range(5, 10);
        for (int i = 0; i < numberOfProjectiles; i++)
        {
            if(player.transform.position.x < leftBound + 3)
            {
                //If player is too close to the edge, limit projectile spawn position range
                projectileSpawnX = Random.Range(player.transform.position.x, player.transform.position.x + 3);
            }
            else if(player.transform.position.x > rightBound - 3)
            {
                projectileSpawnX = Random.Range(player.transform.position.x - 3, player.transform.position.x);
            }
            else
            {
                projectileSpawnX = Random.Range(player.transform.position.x - 3, player.transform.position.x + 3);
            }
            Instantiate(ceilingProjectilePrefab, new Vector3(projectileSpawnX, 6, -2), Quaternion.identity);
            yield return new WaitForSeconds(0.5f);
        }
    }
    private IEnumerator BodyPillarAttack()
    {
        //Create body pillars at the player's current position
        for(int i = 0; i < 3; i++)
        {
            Instantiate(bodyPillarPrefab, new Vector3(player.transform.position.x, 0f, -2f), Quaternion.identity);
            yield return new WaitForSeconds(1.0f);
        }
    }
    private IEnumerator SummonMinionsAttack(int numberOfMinions)
    {
        //Create x minions at Specimen 9's position
        for(int i = 0; i < numberOfMinions; i++)
        {
            Instantiate(minionPrefab, new Vector3(transform.position.x, 0f, -1f), Quaternion.identity);
            yield return new WaitForSeconds(1.0f);
        }
    }
    private IEnumerator HandWaveAttack()
    {
        //Create hand waves moving towards the player from Specimen 9's position
        float currentPositionX = transform.position.x;
        int direction, i = 0;
        if(player.transform.position.x > currentPositionX)
        {
            direction = 1;
        } else
        {
            direction = -1;
        }
        while (i < 8)
        {
            Instantiate(handWavePrefab, new Vector3(currentPositionX + (direction * (2*i)), -3.2f, -1f), Quaternion.identity);
            i += 1;
            yield return new WaitForSeconds(0.25f);
        }
    }

    // HARD Mode Attack Types

    private IEnumerator SweepingCeilingDropAttack()
    {
        //Create ceiling projectiles that drop down towards the player
        //Will start spawning from the left of the arena and move toward the right, and vice versa
        int projectileSpawnX = -11;
        //Sweep Left
        for( int i = 1; i <= 11; i++)
        {
            Instantiate(ceilingProjectilePrefab, new Vector3(projectileSpawnX, 6, -2), Quaternion.identity);
            projectileSpawnX += 2;
            yield return new WaitForSeconds(0.5f);
        }
        yield return new WaitForSeconds(2.5f);
        //Sweep Right
        for( int i = 1; i <= 11; i++)
        {
            Instantiate(ceilingProjectilePrefab, new Vector3(projectileSpawnX, 6, -2), Quaternion.identity);
            projectileSpawnX -= 2;
            yield return new WaitForSeconds(0.5f);
        }
    }
    private IEnumerator PulsingHandWaveAttack()
    {
        int handSpawnX = -11;
        //Sweep Left
        for( int i = 1; i <= 12; i++)
        {
            Instantiate(handWavePrefab, new Vector3(handSpawnX, -3.2f, -1f), Quaternion.identity);
            handSpawnX += 2;
            yield return new WaitForSeconds(0.25f);
        }
        //Sweep Right
        for( int i = 1; i <= 12; i++)
        {
            Instantiate(handWavePrefab, new Vector3(handSpawnX, -3.2f, -1f), Quaternion.identity);
            handSpawnX -= 2;
            yield return new WaitForSeconds(0.25f);
        }
        yield return new WaitForSeconds(1.5f);
        //Pulse Sweep
        for( int i = 1; i <= 12; i++)
        {
            Instantiate(handWavePrefab, new Vector3(handSpawnX, -3.2f, -1f), Quaternion.identity);
            Instantiate(handWavePrefab, new Vector3(handSpawnX * -1, -3.2f, -1f), Quaternion.identity);
            handSpawnX += 2;
            yield return new WaitForSeconds(0.25f);
        }
    }
    private IEnumerator BodyPillarTrapAttack()
    {
        int pillarSpawnX = -11;
        for( int i = 1; i <= 4; i++) // Traps player in area
        {
            Instantiate(bodyPillarPrefab, new Vector3(pillarSpawnX, 0f, -2f), Quaternion.identity);
            Instantiate(bodyPillarPrefab, new Vector3(pillarSpawnX * -1, 0f, -2f), Quaternion.identity);
            pillarSpawnX += 2;
            yield return new WaitForSeconds(0.5f);
        }
        yield return new WaitForSeconds(1.5f);

        // Play this specific attack pattern
        float cpSpawnXPivot = -3.5f;

        for( int j = 1; j <= 2; j++)
        {
            // Left Projectile Wall 
            for( int i = 0; i < 4; i++) { Instantiate(ceilingProjectilePrefab, new Vector3(cpSpawnXPivot + (i * 1), 6, -2), Quaternion.identity); }

            yield return new WaitForSeconds(1.0f);

            // Right Projectile Wall 
            for( int i = 0; i < 4; i++) { Instantiate(ceilingProjectilePrefab, new Vector3((cpSpawnXPivot * -1) - (i * 1), 6, -2), Quaternion.identity); }

            yield return new WaitForSeconds(1.0f);

            // Checker Right
            for( int i = 0; i < 2; i++) { Instantiate(ceilingProjectilePrefab, new Vector3((cpSpawnXPivot * -1) - (i * 1), 6, -2), Quaternion.identity); }
            for( int i = 0; i < 2; i++) { Instantiate(ceilingProjectilePrefab, new Vector3((cpSpawnXPivot * -1) - (i * 1) - 4, 6, -2), Quaternion.identity); }

            yield return new WaitForSeconds(1.0f);

            // Checker Left 
            for( int i = 0; i < 2; i++) { Instantiate(ceilingProjectilePrefab, new Vector3(cpSpawnXPivot + (i * 1), 6, -2), Quaternion.identity); }
            for( int i = 0; i < 2; i++) { Instantiate(ceilingProjectilePrefab, new Vector3(cpSpawnXPivot + (i * 1) + 4, 6, -2), Quaternion.identity); }

            yield return new WaitForSeconds(1.0f);
        }
        // Full Drop
        for( int i = 0; i < 8; i++) { Instantiate(ceilingProjectilePrefab, new Vector3(cpSpawnXPivot + (i * 1), 6, -2), Quaternion.identity); }
    }

    private IEnumerator MinionTrapAttack(int numberOfMinions)
    {
        //Create x minions randomly around the player's position
        float minionSpawnX;
        for(int i = 0; i < numberOfMinions; i++)
        {
            if(player.transform.position.x < leftBound + 5)
            {
                //If player is too close to the edge, limit minion spawn position range
                minionSpawnX = Random.Range(player.transform.position.x, player.transform.position.x + 5);
            }
            else if(player.transform.position.x > rightBound - 5)
            {
                minionSpawnX = Random.Range(player.transform.position.x - 5, player.transform.position.x);
            }
            else
            {
                minionSpawnX = Random.Range(player.transform.position.x - 5, player.transform.position.x + 5);
            }
            Instantiate(minionPrefab, new Vector3(minionSpawnX, 0f, -1f), Quaternion.identity);
            yield return new WaitForSeconds(1.0f);
        }
    }

    private IEnumerator DeadManVolleyAttack()
    {
        //Create a volley orb that move towards the player; this orb must be reflected multiple times.
        yield return new WaitForSeconds(2f);
        Instantiate(volleyOrbPrefab, transform.position, Quaternion.identity);
        SoundManager.Instance.PlaySfx("specimen9_shoot_volley");
        yield return new WaitForSeconds(0.5f);
        
    }

    public void Stun()
    {
        // Called when Specimen 9 is hit by a reflected volley orb
        StartCoroutine(StunTransition(transitionDuration));
        
        isStunned = true;
        currentState = InteractionState.Stunned;
        currentWellness = WellnessState.Vulnerable;
        bc.size = new Vector2(1, 0.692f);
        bc.offset = new Vector2(0f, 0f);

        stunTimer = stunDuration;
        animator.SetFloat("stun_timer", stunTimer);
        animator.SetTrigger("stunned");
        
        player.GetComponent<Player>().infStamina = true;
        
        // Disable all disruption screen effects and trigger hit indicator
        Game gameInstance = GameObject.Find("Game_Manager").GetComponent<Game>();
        gameInstance.hitIndicatorEffect.animator.SetTrigger("begin");
        gameInstance.staticEffect.activeTimer = 0f;
        gameInstance.bloodDripEffect.animator.speed = 0f;
        gameInstance.bloodDripEffect.animator.Play("BloodDrip_Wait", -1, 0f);
        gameInstance.takeTheDeadEffect.activeTimer = 0f;
    }
    private IEnumerator StunTransition(float duration)
    {
        //Upon being stunned, Specimen 9 will lerp to the ground and become susceptible to damage
        yield return StartCoroutine(LerpToPosition(new Vector3(transform.position.x, -0.99f, transform.position.z), duration));
    }

    private IEnumerator LerpToPosition(Vector3 targetPos, float duration)
    {
        //Lerp from current position to target position over the specified duration
        float elapsedTime = 0f;
        Vector3 startingPos = transform.position;
        while (elapsedTime < duration)
        {
            transform.position = Vector3.Lerp(startingPos, targetPos, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        transform.position = targetPos;
    }

    private IEnumerator RecoveryTransition(float duration)
    {
        currentWellness = WellnessState.Invulnerable;
        isStunned = false;
        player.GetComponent<Player>().infStamina = false;
        
        // Restore disruption effects
        gameInstance.bloodDripEffect.animator.speed = 1f;
        
        //When the stun timer ends, Specimen 9 will lerp back to its original position
        yield return StartCoroutine(LerpToPosition(new Vector3(transform.position.x, 1.5f, transform.position.z), duration));
        //Pause briefly at the top before lerping to a random horizontal position
        yield return new WaitForSeconds(0.5f);
    }

    // Other Methods

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.tag == "Player" && currentState != InteractionState.Stunned && currentWellness != WellnessState.Dead)
        {
            collision.GetComponent<Player>().DamagePlayer(20);
        }
    }

    public void DamageEnemy(int DMG) 
    {
        if(currentWellness == WellnessState.Vulnerable)
        {
            HP -= DMG;
            Debug.Log("Specimen 9 took " + DMG + " damage. Current HP: " + HP);
            if (HP <= 0) 
            { 
                Invoke("Dead", 0.0f);
            }
            else 
            {
                StartCoroutine(SpriteShake(0.2f, 0.05f));
                StartCoroutine(DamageFlicker());
            }
        }
    }

    private IEnumerator DamageFlicker()
    {
        // Specimen 9 flickers when damaged
        currentWellness = WellnessState.Invulnerable;
        Physics2D.IgnoreLayerCollision(6, 7, true);
        for(int i = 0; i < numOfIFlashes; i++)
        {
            spriteRend.color = new Color(1.0f, 0.0f, 0.0f, 0.25f);
            yield return new WaitForSeconds( 1f / numOfIFlashes );
            // Invert Sprite color to create a flashing effect
            spriteRend.color = Color.white;
            yield return new WaitForSeconds( 1f / numOfIFlashes );
        }
        Physics2D.IgnoreLayerCollision(6, 7, false);
        currentWellness = WellnessState.Vulnerable;
    }

    private IEnumerator SpawnParticleEffect(GameObject prefab, Vector3 position)
    {
        // Spawn particle effect at the given position
        Instantiate(prefab, position, Quaternion.identity);
        yield return null;
    }

    private IEnumerator SpriteShake(float duration, float magnitude)
    {
        // Shake the sprite to indicate damage
        Vector3 originalPos = transform.position;
        float elapsed = 0.0f;

        while (elapsed < duration)
        {
            float offsetX = Random.Range(-1f, 1f) * magnitude;
            float offsetY = Random.Range(-1f, 1f) * magnitude;
            transform.position = new Vector3(originalPos.x + offsetX, originalPos.y + offsetY, originalPos.z);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = originalPos;
    }
    
    private void Dead()
    {
        currentWellness = WellnessState.Dead;
        // Disable collider to prevent further interactions
        bc.enabled = false;
        // Play death animation coroutine
        StartCoroutine(DeathAnim());
    }

    private IEnumerator DeathAnim()
    {
        // Specimen 9 death animation
        spriteRend.color = new Color(1.0f, 0.0f, 0.0f, 1.0f);
        StartCoroutine(SpriteShake(5.0f, 0.2f));
        for(int i = 0; i < 10; i++)
        {
            Instantiate(explosionParticleEffectPrefab, ParticleEffectOrientationTransform, Quaternion.identity);
            StartCoroutine(SpawnParticleEffect(chunkExplosionPrefab, ParticleEffectOrientationTransform));
            SoundManager.Instance.PlaySfx("explosion");
            spriteRend.color = new Color(1.0f, 0.0f, 0.0f, 1.0f - (i * 0.1f));
            yield return new WaitForSeconds(0.3f);
        }
        yield return new WaitForSeconds(0.5f);
        Destroy(gameObject);
        //Debug.Log("Specimen 9 Defeated!");
    }

    private IEnumerator PlayVolleyWindupSFX()
    {
        for(int i = 0; i < 4; i++)
        {
            SoundManager.Instance.PlaySfx("specimen9_charge_volley");
            yield return new WaitForSeconds(1.0f);
        }
    }
}