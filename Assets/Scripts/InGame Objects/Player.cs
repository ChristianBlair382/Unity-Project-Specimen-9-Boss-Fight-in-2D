using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

enum PlayerPhysicalState
{
    Grounded = 0,
    Airborne = 1
}
enum PlayerInteractionState
{
    Idle = 0,
    Walking = 1,
    Jumping = 2,
    Attacking = 3
}
enum PlayerWellnessState
{
    Vulnerable = 0,
    Invulnerable = 1,
    Dead = 2
}

public class Player : MonoBehaviour
{
    // Player Statistics
    [SerializeField] PlayerInteractionState interactionState = PlayerInteractionState.Idle;
    [SerializeField] PlayerPhysicalState physicalState = PlayerPhysicalState.Airborne;
    [SerializeField] PlayerWellnessState wellnessState = PlayerWellnessState.Vulnerable;
    [SerializeField] private float HP = 100f;
    [SerializeField] private float STM = 100f;
    private float 
        Horizontal_SPD = 4f,
        Vertical_SPD = 8f,
        HPRegenDelay = 4.0f,
        STMRegenDelay = 1.0f,
        HPRegenTimer = 0.0f,
        STMRegenTimer = 0.0f,
        HPRegenRate = 2f,
        STMRegenRate = 5f;
    private int 
        ATK_Power = 1,
        numOfFlashes = 20;
    public Vector2 ATK_Size;
    private bool 
        posLock = false,
        attackInProgress = false,
        attackAnimationStarted = false,
        axeAttackExecuted = false,
        attackStartedFromBuffer = false,
        attackBuffered = false;
    public bool 
        movementLocked = false,
        canInteract = true,
        infStamina = false,
        infHealth = false;
    [SerializeField] private float iFrameTimer = 2.0f;
    public int hits_taken = 0;

    // Unity Components
    private Rigidbody2D rb;
    private SpriteRenderer spriteRend;
    private Animator anim;
    private static readonly int AxeAttackStateHash = Animator.StringToHash("Player_Attack");
    private static readonly int AxeAttackFullPathHash = Animator.StringToHash("Base Layer.Player_Attack");
    //[SerializeField] private Collider2D[] colliders;
    private BoxCollider2D physicalCollider;
    //private BoxCollider2D interactionCollider;
    public GameObject 
        ATKHitBoxInstance,
        chunkParticleEffectPrefab,
        slashParticleEffectPrefab;
    public LayerMask enemies;
    [SerializeField] private SpriteRenderer interactionPromptRenderer;
    private Vector3 ParticleEffectOrientationTransform;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        //colliders = GetComponentsInChildren<Collider2D>();
        physicalCollider = GetComponentInChildren<BoxCollider2D>();
        spriteRend = GetComponent<SpriteRenderer>();
        //interactionCollider = colliders[1] as BoxCollider2D;
        anim = GetComponent<Animator>();

        if(interactionPromptRenderer != null)
        {
            interactionPromptRenderer.enabled = false;
        }
    }

    private void Update()
    {
        if(wellnessState == PlayerWellnessState.Dead) { return; }

        UpdateAttackLock();

        if(!movementLocked)
        {
            // Handle Movement
            MoveHorizontal();
            Jump();
            // Handle Attacking
            AttackCheck();
        }

        AnimatorUpdater();

        // Handle Stat Regeneration
        RegenerateStats();
        // Handle Interactions
        InteractionCheck();
        MaintainInteractionPromptOrientation();
        ParticleEffectOrientationTransform = new Vector3(transform.position.x + Random.Range(-0.5f, 0.5f), transform.position.y + Random.Range(-0.5f, 0.5f), transform.position.z - 1.0f);
    }

    // Update Methods
    private void MoveHorizontal()
    {
        if(attackInProgress)
        {
            return;
        }

        float horizontalInput = Input.GetAxis("Horizontal");
        if(horizontalInput != 0 && !posLock)
        {
            if(horizontalInput > 0)
            {
                transform.localScale = new Vector3(2, 2, 1);
            }
            else if(horizontalInput < 0)
            {
                transform.localScale = new Vector3(-2, 2, 1);
            }
            interactionState = PlayerInteractionState.Walking;
            rb.velocity = new Vector2(horizontalInput * Horizontal_SPD, rb.velocity.y);
        }
        else
        {
            if(rb.velocity.x <= 0.01f && rb.velocity.x >= -0.01f)
            {
                rb.velocity = new Vector2(0, rb.velocity.y);
                interactionState = PlayerInteractionState.Idle;
            }
        }
    }
    private void Jump()
    {
        if(Input.GetButtonDown("Jump") && (interactionState != PlayerInteractionState.Jumping || interactionState != PlayerInteractionState.Attacking) && physicalState == PlayerPhysicalState.Grounded && !posLock)
        {
            rb.AddForce(new Vector2(0, Vertical_SPD), ForceMode2D.Impulse);
            interactionState = PlayerInteractionState.Jumping;
            physicalState = PlayerPhysicalState.Airborne;
            SoundManager.Instance.PlaySfx("jump");
        }
    }
    private void AttackCheck()
    {
        if(attackInProgress)
        {
            if(Input.GetButtonDown("Fire1") ||
                (!attackStartedFromBuffer && attackAnimationStarted && Input.GetButton("Fire1")))
            {
                attackBuffered = true;
            }
            return;
        }

        if(STM >= 25f){
            if(Input.GetButtonDown("Fire1") && interactionState != PlayerInteractionState.Jumping && physicalState == PlayerPhysicalState.Grounded)
            {
                StartAxeAttack(false);
            }
            if(Input.GetButtonUp("Fire1"))
            {
                if(rb.velocity.x == 0)
                {
                    interactionState = PlayerInteractionState.Idle;
                } else
                {
                    interactionState = PlayerInteractionState.Walking;
                }
            }
        }
    }

    private void StartAxeAttack(bool playAnimationImmediately, bool startedFromBuffer = false)
    {
        rb.velocity = new Vector2(0, 0);
        posLock = true;
        attackInProgress = true;
        attackAnimationStarted = false;
        axeAttackExecuted = false;
        attackStartedFromBuffer = startedFromBuffer;
        attackBuffered = false;
        interactionState = PlayerInteractionState.Attacking;

        if(playAnimationImmediately)
        {
            anim.Play(AxeAttackFullPathHash, 0, 0f);
        }
    }

    private void UpdateAttackLock()
    {
        if(!attackInProgress)
        {
            return;
        }

        AnimatorStateInfo currentState = anim.GetCurrentAnimatorStateInfo(0);
        bool attackStateActive = currentState.shortNameHash == AxeAttackStateHash;
        if(anim.IsInTransition(0))
        {
            AnimatorStateInfo nextState = anim.GetNextAnimatorStateInfo(0);
            attackStateActive |= nextState.shortNameHash == AxeAttackStateHash;
        }

        if(attackStateActive)
        {
            attackAnimationStarted = true;
        }
        else if(attackAnimationStarted)
        {
            bool startBufferedAttack = attackBuffered;
            attackInProgress = false;
            attackAnimationStarted = false;
            axeAttackExecuted = false;
            attackStartedFromBuffer = false;
            attackBuffered = false;
            posLock = false;

            if(STM >= 25f && interactionState != PlayerInteractionState.Jumping && physicalState == PlayerPhysicalState.Grounded && !movementLocked)
            {
                if(startBufferedAttack)
                {
                    StartAxeAttack(true, true);
                }
                else if(Input.GetButton("Fire1"))
                {
                    StartAxeAttack(false);
                }
            }
        }
    }

    private void AnimatorUpdater()
    {
        // Update Animator Parameters based on physicalState and interactionState
        anim.SetInteger("physicalEnumState", (int)physicalState);
        anim.SetInteger("interactionEnumState", (int)interactionState);
        anim.SetInteger("x_velocity", (int)rb.velocity.x);
        anim.SetFloat("y_velocity", rb.velocity.y);
        anim.SetBool("leftmousebutton_active", Input.GetButton("Fire1"));
    }

    private void RegenerateStats()
    {
        // Health Regeneration
        if(PlayerPrefs.GetInt("HardModeEnabled") != 1) // Don't regen health if hard mode is enabled.
        {
            if(HP < 100f)
            {
                HPRegenDelay -= Time.deltaTime;
                if(HPRegenDelay <= 0.0f)
                {
                    HPRegenTimer += Time.deltaTime;
                    if(HPRegenTimer >= 0.5f)
                    {
                        HP += HPRegenRate;
                        if(HP > 100f)
                        {
                            HP = 100f;
                        }
                        HPRegenTimer = 0.0f;
                    }
                }
            }
        }
        

        // Stamina Regeneration
        if(STM < 100f)
        {
            STMRegenDelay -= Time.deltaTime;
            if(STMRegenDelay <= 0.0f)
            {
                STMRegenTimer += Time.deltaTime;
                if(STMRegenTimer >= 0.25f)
                {
                    STM += STMRegenRate;
                    if(STM > 100f)
                    {
                        STM = 100f;
                    }
                    STMRegenTimer = 0.0f;
                }
            }
        }
    }

    private void InteractionCheck()
    {
        if(!movementLocked && physicalState == PlayerPhysicalState.Grounded && (interactionState == PlayerInteractionState.Idle || interactionState == PlayerInteractionState.Walking))
        {
            canInteract = true;
        }
        else
        {
            canInteract = false;
        }
    }

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;
        if(locked)
        {
            rb.velocity = new Vector2(0, rb.velocity.y);
            posLock = true;
        }
    }

    // Action Methods
    private void AxeAttack()
    {
        if(!attackInProgress || axeAttackExecuted)
        {
            return;
        }

        attackAnimationStarted = true;
        axeAttackExecuted = true;

        Collider2D[] enemy = Physics2D.OverlapBoxAll(ATKHitBoxInstance.transform.position, ATK_Size, enemies);

        foreach(Collider2D enemyGameObject in enemy)
        {
            Vector3 particleEffectPosition = new Vector3(enemyGameObject.transform.position.x, enemyGameObject.transform.position.y, enemyGameObject.transform.position.z - 1.0f);
            if (enemyGameObject.tag == "Minion")
            {
                StartCoroutine(SpawnParticleEffectOnObject(slashParticleEffectPrefab, particleEffectPosition));
                enemyGameObject.GetComponent<Minion>().DamageEnemy(ATK_Power);
                enemyGameObject.GetComponent<Minion>().Knockback(transform.localScale.x);
                SoundManager.Instance.PlaySfx("axe_atk_hit");
            } else if (enemyGameObject.tag == "Specimen9")
            {
                StartCoroutine(SpawnParticleEffectOnObject(slashParticleEffectPrefab, particleEffectPosition));
                StartCoroutine(SpawnParticleEffectOnObject(chunkParticleEffectPrefab, particleEffectPosition));
                enemyGameObject.GetComponent<Specimen_9>().DamageEnemy(ATK_Power);
                SoundManager.Instance.PlaySfx("axe_atk_hit");
            } else if (enemyGameObject.tag == "VolleyOrb")
            {
                enemyGameObject.GetComponent<VolleyOrb>().ReflectOrb();
                SoundManager.Instance.PlaySfx("explosion");
            }
        }
        if(!infStamina)
            STM -= 10f;
            STMRegenDelay = 0.5f;
    }
    // Other Methods
    private void FinishAxeAttackAnimation()
    {
        if(!attackInProgress)
        {
            return;
        }

        interactionState = PlayerInteractionState.Idle;
    }

    public void PlayAxeATKSound()
    {
        float sfxSelector = Random.Range(0.0f, 1.0f);
        if(sfxSelector >= 0.5f)
        {
            SoundManager.Instance.PlaySfx("axe_atk_1");
        } else
        {
            SoundManager.Instance.PlaySfx("axe_atk_2");
        }
    }

    // Keep the prompt's world orientation stable when the player flips via localScale.
    private void MaintainInteractionPromptOrientation()
    {
        if(interactionPromptRenderer == null)
        {
            return;
        }

        Transform promptTransform = interactionPromptRenderer.transform;
        if(promptTransform == transform)
        {
            return;
        }

        Vector3 promptLocalScale = promptTransform.localScale;
        float desiredX = transform.localScale.x < 0f ? -Mathf.Abs(promptLocalScale.x) : Mathf.Abs(promptLocalScale.x);
        if(!Mathf.Approximately(promptLocalScale.x, desiredX))
        {
            promptLocalScale.x = desiredX;
            promptTransform.localScale = promptLocalScale;
        }
    }

    public void SetInteractionPromptVisible(bool isVisible)
    {
        if(interactionPromptRenderer == null)
        {
            return;
        }

        interactionPromptRenderer.enabled = isVisible;
    }

    public bool HasInteractionPrompt()
    {
        return interactionPromptRenderer != null;
    }
    private IEnumerator Invulnerable()
    {
        gameObject.layer = LayerMask.NameToLayer("Intangible");
        for(int i = 0; i < numOfFlashes; i++)
        {
            spriteRend.color = new Color(0, 0, 0, 0.0f);
            yield return new WaitForSeconds( iFrameTimer / (numOfFlashes * 4) );
            spriteRend.color = Color.white;
            yield return new WaitForSeconds( iFrameTimer / (numOfFlashes * 4) );
        }
        gameObject.layer = LayerMask.NameToLayer("Player");
        wellnessState = PlayerWellnessState.Vulnerable;
    }
    public void DamagePlayer(int DMG) 
    {
        if(!infHealth)
        {
            HP -= DMG;
            hits_taken++;
            HPRegenDelay = 10.0f;
            attackInProgress = false;
            attackAnimationStarted = false;
            axeAttackExecuted = false;
            attackStartedFromBuffer = false;
            attackBuffered = false;
            posLock = false;
            interactionState = PlayerInteractionState.Idle;
            //Debug Message
            //Debug.Log("Player took " + DMG + " damage.");
            if(HP <= 0) 
            {
                gameObject.layer = LayerMask.NameToLayer("Intangible");
                wellnessState = PlayerWellnessState.Dead;
                Debug.Log("Player has died.");
            } else {
                anim.SetTrigger("damaged");
                wellnessState = PlayerWellnessState.Invulnerable;
                StartCoroutine(Invulnerable());
            }
            float sfxSelector = Random.Range(0.0f, 1.0f);
            if(sfxSelector >= 0.5f)
            {
                SoundManager.Instance.PlaySfx("take_dmg_1");
            } else
            {
                SoundManager.Instance.PlaySfx("take_dmg_2");
            }
        }
    }

    public void LookUpAnim()
    {
        anim.SetTrigger("gameovervictorytrigger");
        StartCoroutine(RotateOnInterval());
    }

    private IEnumerator RotateOnInterval()
    {
        for(int i = 0; i < 6; i++)
        {
            yield return new WaitForSeconds(0.5f);
            transform.rotation = Quaternion.Euler(transform.rotation.x, 180f, transform.rotation.z);
            yield return new WaitForSeconds(0.5f);
            transform.rotation = Quaternion.Euler(transform.rotation.x, 0f, transform.rotation.z);
        }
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

    //FETCH AND SET METHODS
    public float GetHP(){ return HP; }
    public float GetSTM(){ return STM; }
    public int GetHitsTaken(){ return hits_taken; }
    private void SetHP(float newHP){ HP = newHP; }
    private void SetSTM(float newSTM){ STM = newSTM; }

    // Collision Methods
    // Using Collision methods for simplicity; can be optimized with Raycasts or GroundCheck objects
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if(collision.gameObject.CompareTag("Floor"))
        {
            //interactionState = PlayerInteractionState.Idle;
            physicalState = PlayerPhysicalState.Grounded;
        }
    }
    
    private void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(ATKHitBoxInstance.transform.position, ATK_Size);
    }
}
