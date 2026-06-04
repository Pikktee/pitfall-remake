using UnityEngine;

namespace Pitfall.Player
{
    /// <summary>
    /// Reine Pendel-Simulation für das Lianen-Schwingen (kein MonoBehaviour) –
    /// dadurch in EditMode-Tests deterministisch prüfbar. Winkel 0 = senkrecht
    /// nach unten; positiver Winkel = nach rechts ausgelenkt.
    ///
    /// Position(θ)  = pivot + L · (sin θ, −cos θ)
    /// Tangente(θ)  = (cos θ, sin θ)   → Geschwindigkeit beim Loslassen = L · ω · Tangente
    /// </summary>
    public class Pendulum
    {
        public float Length;
        public float Angle;           // rad
        public float AngularVelocity; // rad/s
        public float Damping;         // 1/s

        /// <summary>Maximaler Auslenkwinkel (rad). Verhindert einen Überschlag; Standard: kein Limit.</summary>
        public float MaxAngle = Mathf.PI;

        /// <summary>Integriert einen Zeitschritt (semi-implizit). pumpAccel = Spieler-Anschub.</summary>
        public void Step(float dt, float gravity, float pumpAccel = 0f)
        {
            float alpha = -(gravity / Length) * Mathf.Sin(Angle)
                          + pumpAccel
                          - Damping * AngularVelocity;
            AngularVelocity += alpha * dt;
            Angle += AngularVelocity * dt;
            ClampToMaxAngle();
        }

        /// <summary>Hält den Winkel im erlaubten Bereich und stoppt am Anschlag (kein Überschlag).</summary>
        private void ClampToMaxAngle()
        {
            if (Angle > MaxAngle)
            {
                Angle = MaxAngle;
                if (AngularVelocity > 0f)
                    AngularVelocity = 0f;
            }
            else if (Angle < -MaxAngle)
            {
                Angle = -MaxAngle;
                if (AngularVelocity < 0f)
                    AngularVelocity = 0f;
            }
        }

        public Vector2 PositionFrom(Vector2 pivot)
        {
            return pivot + Length * new Vector2(Mathf.Sin(Angle), -Mathf.Cos(Angle));
        }

        public Vector2 TangentialVelocity()
        {
            return Length * AngularVelocity * new Vector2(Mathf.Cos(Angle), Mathf.Sin(Angle));
        }

        /// <summary>
        /// Initialisiert das Pendel beim Greifen aus Spielerposition und -geschwindigkeit.
        /// Die Seillänge ergibt sich aus dem aktuellen Abstand (geklemmt), sodass kein
        /// Positionssprung entsteht; ω aus der tangentialen Komponente der Geschwindigkeit.
        /// </summary>
        public static Pendulum FromGrab(Vector2 pivot, Vector2 playerPosition, Vector2 velocity,
            float maxLength, float minLength, float damping)
        {
            Vector2 toPlayer = playerPosition - pivot;
            float length = Mathf.Clamp(toPlayer.magnitude, minLength, maxLength);
            float angle = Mathf.Atan2(toPlayer.x, -toPlayer.y);
            var tangent = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float omega = Vector2.Dot(velocity, tangent) / length;

            return new Pendulum
            {
                Length = length,
                Angle = angle,
                AngularVelocity = omega,
                Damping = damping
            };
        }
    }
}
