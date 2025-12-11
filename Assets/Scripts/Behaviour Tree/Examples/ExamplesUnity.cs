using System.Collections;
using UnityEngine;

namespace BehaviourTree.Examples
{
    #region Unity Logger

    public class UnityBTLogger : IBTLogger
    {
        public void Log(string tag, string message)
        {
            Debug.Log($"[{tag}] {message}");
        }

        public void LogWarning(string tag, string message)
        {
            Debug.LogWarning($"[{tag}] {message}");
        }

        public void LogError(string tag, string message)
        {
            Debug.LogError($"[{tag}] {message}");
        }
    }

    #endregion

    #region Example Type

    public enum ExampleType
    {
        Sequence,
        Selector,
        Decorator,
        Parallel,
        Patrol
    }

    #endregion

    #region Unity Tasks

    public class ChangeColorTask : BTTask
    {
        public Renderer TargetRenderer { get; set; }
        public Color TargetColor { get; set; }
        public MonoBehaviour Runner { get; set; }

        public override void Execute()
        {
            base.Execute();

            if (TargetRenderer == null)
            {
                BTLogger.LogError("ChangeColorTask", "TargetRenderer is null");
                Fail();
                return;
            }

            TargetRenderer.material.color = TargetColor;
            BTLogger.Log("ChangeColorTask", $"Color changed to {TargetColor}");
            Succeed();
        }
    }

    public class ChangeScaleTask : BTTask
    {
        public Transform Target { get; set; }
        public Vector3 TargetScale { get; set; }
        public MonoBehaviour Runner { get; set; }

        public override void Execute()
        {
            base.Execute();

            if (Target == null)
            {
                BTLogger.LogError("ChangeScaleTask", "Target is null");
                Fail();
                return;
            }

            Target.localScale = TargetScale;
            BTLogger.Log("ChangeScaleTask", $"Scale changed to {TargetScale}");
            Succeed();
        }
    }

    public class WaitTask : BTTask
    {
        public float Duration { get; set; } = 1f;
        public MonoBehaviour Runner { get; set; }

        Coroutine m_coroutine;

        public override void Execute()
        {
            base.Execute();

            if (Runner == null)
            {
                BTLogger.LogError("WaitTask", "Runner is null");
                Fail();
                return;
            }

            BTLogger.Log("WaitTask", $"Waiting for {Duration}s");
            m_coroutine = Runner.StartCoroutine(WaitCoroutine());
        }

        IEnumerator WaitCoroutine()
        {
            yield return new WaitForSeconds(Duration);
            Succeed();
        }

        protected override void OnRelease()
        {
            if (m_coroutine != null && Runner != null)
            {
                Runner.StopCoroutine(m_coroutine);
                m_coroutine = null;
            }
        }
    }

    public class MoveToTask : BTTask
    {
        public Transform Target { get; set; }
        public Vector3 Destination { get; set; }
        public float Speed { get; set; } = 2f;
        public MonoBehaviour Runner { get; set; }

        Coroutine m_coroutine;

        public override void Execute()
        {
            base.Execute();

            if (Target == null || Runner == null)
            {
                BTLogger.LogError("MoveToTask", "Target or Runner is null");
                Fail();
                return;
            }

            BTLogger.Log("MoveToTask", $"Moving to {Destination}");
            m_coroutine = Runner.StartCoroutine(MoveCoroutine());
        }

        IEnumerator MoveCoroutine()
        {
            while (Vector3.Distance(Target.position, Destination) > 0.01f)
            {
                Target.position = Vector3.MoveTowards(Target.position, Destination, Speed * Time.deltaTime);
                yield return null;
            }

            Target.position = Destination;
            Succeed();
        }

        protected override void OnRelease()
        {
            if (m_coroutine != null && Runner != null)
            {
                Runner.StopCoroutine(m_coroutine);
                m_coroutine = null;
            }
        }
    }

    #endregion
}
