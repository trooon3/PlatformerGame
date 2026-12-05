using UnityEngine;

namespace Controller
{
    public interface ICoinPhysicsHandler
    {
        void Initialize(LayerMask groundLayer);

        void StopPhysics();
    }
}
