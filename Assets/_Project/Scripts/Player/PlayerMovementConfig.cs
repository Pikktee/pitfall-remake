using UnityEngine;

namespace Pitfall.Player
{
    /// <summary>
    /// Datengetriebenes Tuning der Spielerbewegung. Als ScriptableObject, damit
    /// das Bewegungsgefühl ohne Code-Änderung im Editor balanciert werden kann.
    /// </summary>
    [CreateAssetMenu(menuName = "Pitfall/Player Movement Config", fileName = "PlayerMovementConfig")]
    public class PlayerMovementConfig : ScriptableObject
    {
        [Header("Horizontal")]
        [Tooltip("Maximale Laufgeschwindigkeit in Einheiten/Sekunde.")]
        public float moveSpeed = 7f;
        [Tooltip("Beschleunigung am Boden Richtung Zielgeschwindigkeit.")]
        public float groundAccel = 80f;
        [Tooltip("Abbremsung am Boden, wenn kein Input anliegt.")]
        public float groundDecel = 100f;
        [Tooltip("Luftkontrolle: Beschleunigung während Sprung/Fall.")]
        public float airAccel = 40f;
        [Range(0f, 0.5f)]
        [Tooltip("Stick-/Achsenwerte darunter gelten als 0.")]
        public float inputDeadzone = 0.2f;

        [Header("Jump")]
        [Tooltip("Anfangsgeschwindigkeit nach oben beim Absprung.")]
        public float jumpForce = 15f;
        [Tooltip("Basis-Gravitationsskala des Rigidbody2D.")]
        public float baseGravityScale = 4f;
        [Tooltip("Gravitations-Multiplikator beim Fallen (knackigeres Landen).")]
        public float fallGravityMult = 1.8f;
        [Tooltip("Gravitations-Multiplikator beim Steigen, wenn Sprung losgelassen (variable Sprunghöhe).")]
        public float lowJumpGravityMult = 2.6f;
        [Tooltip("Maximale Fallgeschwindigkeit (Betrag).")]
        public float maxFallSpeed = 24f;

        [Header("Forgiveness")]
        [Range(0f, 0.3f)]
        [Tooltip("Zeitfenster nach Verlassen des Bodens, in dem noch gesprungen werden darf.")]
        public float coyoteTime = 0.1f;
        [Range(0f, 0.3f)]
        [Tooltip("Zeitfenster, in dem ein zu früher Sprungdruck gepuffert wird.")]
        public float jumpBufferTime = 0.1f;

        [Header("Vine / Swing")]
        [Tooltip("Effektive Gravitation für das Pendel beim Lianen-Schwingen.")]
        public float vineGravity = 18f;
        [Tooltip("Dämpfung des Schwungs (0 = ungedämpft). Niedrig = Tarzan segelt im Bogen, Impuls bleibt erhalten.")]
        public float swingDamping = 0.06f;
        [Tooltip("Pump-Stärke. Eingabe MIT der Bewegung führt Energie zu (Tarzan tritt vor), GEGEN die Bewegung bremst; am Scheitelpunkt null. Begrenzt unter das Gravitations-Rückstellmoment (kein Festkleben).")]
        public float swingPumpAccel = 2.5f;
        [Tooltip("Multiplikator auf die Geschwindigkeit beim Loslassen (knackiger Absprung).")]
        public float swingReleaseBoost = 1.25f;
        [Range(20f, 170f)]
        [Tooltip("Maximaler Auslenkwinkel (Grad). Verhindert einen Überschlag.")]
        public float maxSwingAngle = 100f;
        [Tooltip("Sperre nach dem Loslassen, bevor erneut gegriffen werden kann.")]
        public float vineRegrabCooldown = 0.35f;
        [Tooltip("Kürzeste Seillänge (wie weit man nach oben klettern bzw. wie nah man am Pivot greifen kann).")]
        public float swingMinLength = 1.2f;
        [Tooltip("Obergrenze der Tangentialgeschwindigkeit IM MOMENT DES GREIFENS. Verhindert den kurzen, sehr starken Ausschlag beim Erstkontakt (Anti-Spike).")]
        public float swingMaxGrabSpeed = 11f;
        [Tooltip("Klettergeschwindigkeit am Seil (Einheiten/Sekunde): Hoch/Runter verkürzt/verlängert das Seil, während man hängt.")]
        public float climbOnVineSpeed = 3.5f;
        [Tooltip("Zusätzlicher Aufwärts-Schub beim Loslassen der Liane (Einheiten/Sekunde) -> fühlt sich wie ein echter Absprung an, nicht wie ein bloßes Fallenlassen.")]
        public float swingReleaseLift = 4f;

        [Header("Leiter / Klettern")]
        [Tooltip("Klettergeschwindigkeit (Einheiten/Sekunde) auf der Leiter.")]
        public float climbSpeed = 7f;
    }
}
