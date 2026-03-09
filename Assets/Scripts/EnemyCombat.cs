using UnityEngine;

public class EnemyCombat : MonoBehaviour
{
    [SerializeField] private float health = 100.0f;

    private void OnCollisionEnter(Collision other)
    {
        print("Hit");
        if (other.gameObject.CompareTag("Bullet"))
        {
            health -= 10.0f;
            if (health <= 0)
            {
                // 1. Buscamos al PlayerController en la escena
                PlayerController player = Object.FindFirstObjectByType<PlayerController>();

                // 2. Si lo encontramos, le avisamos que acabamos de morir
                if (player != null)
                {
                    player.EnemyKilled();
                }

                // 3. Actualizamos el puntaje y destruimos al enemigo
                ScoreManager.Instance.UpdateScore(100);
                Destroy(gameObject);
            }
        }
    }
}
