using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


/// <summary>
/// The ProximityActivationManager will enable and disable objects based on their proximity to a target object.
/// Place this component on a manager object.
///
/// Objects are automatically regiested with the manager if they have a `ProximityRegistration`
/// behaviour attached to the object.
/// </summary>
public class ProximityActivationManager : MonoBehaviour
{
    [Header("Target")]
    [SerializeField, Tooltip("The target to detect proximity to. If null the system will attempt to find the player on startup.")]
    Transform m_ProximityTarget;

    [Header("Tick")]
    [SerializeField, Tooltip("The frequency, in seconds, at which to evaluate distances from the target and to enable/disable managed objects. Not that not every object will be evaluated on every tick. Ones that are closer to the target will be evaluated more frequently.")]
    float m_TickFrequency = 0.5f;

    HashSet<ProximityRegistration> m_FrequentlyManagedObjects = new HashSet<ProximityRegistration>();
    HashSet<ProximityRegistration> m_MidFrequencyManagedObjects = new HashSet<ProximityRegistration>();
    HashSet<ProximityRegistration> m_InfrequentManagedObjects = new HashSet<ProximityRegistration>();

    Transform ProximityTarget
    {
        get {
            return m_ProximityTarget; 
        }
    }
    /// <summary>
    /// Unity's Start method, called on the frame when a script is enabled just before any of the Update methods are called the first time.
    /// Starts the coroutine to evaluate proximity.
    /// </summary>
    private void Start()
    {
        StartCoroutine(EvalauteCo());
    }
    
    /// <summary>
    /// Adds a ProximityRegistration object to the frequently managed objects set and disables it.
    /// </summary>
    /// <param name="obj">The ProximityRegistration object to add.</param>
    internal void Add(ProximityRegistration obj)
    {
        //obj.Disable();
        m_FrequentlyManagedObjects.Add(obj);
    }

    /// <summary>
    /// Coroutine that evaluates the proximity of objects at different frequencies.
    /// </summary>
    /// <returns>IEnumerator for the coroutine.</returns>
    private IEnumerator EvalauteCo()
    {
        while (true)
        {
            // First cycle check all
            EvaluateAll(m_InfrequentManagedObjects);
            yield return new WaitForSeconds(m_TickFrequency);

            EvaluateAll(m_MidFrequencyManagedObjects);
            yield return new WaitForSeconds(m_TickFrequency);

            EvaluateAll(m_FrequentlyManagedObjects);
            yield return new WaitForSeconds(m_TickFrequency);

            // Second cycle check only mid and near
            EvaluateAll(m_MidFrequencyManagedObjects);
            yield return new WaitForSeconds(m_TickFrequency);

            EvaluateAll(m_FrequentlyManagedObjects);
            yield return new WaitForSeconds(m_TickFrequency);

            // Third cycle check only near
            EvaluateAll(m_FrequentlyManagedObjects);
            yield return new WaitForSeconds(m_TickFrequency);
        }
    }

    /// <summary>
    /// Evaluates all objects in the given set for proximity to the target.
    /// </summary>
    /// <param name="set">The set of ProximityRegistration objects to evaluate.</param>
    private void EvaluateAll(HashSet<ProximityRegistration> set)
    {
        for (int i = set.Count - 1; i >= 0; i--)
        {
            Evaluate(set.ElementAt(i), set);
        }
    }

    /// <summary>
    /// Evaluates a single ProximityRegistration object for proximity to the target and updates its state accordingly.
    /// </summary>
    /// <param name="obj">The ProximityRegistration object to evaluate.</param>
    /// <param name="currentSet">The current set the object belongs to.</param>
    private void Evaluate(ProximityRegistration obj, HashSet<ProximityRegistration> currentSet)
    {
        if (!ProximityTarget || !obj) return;

        float distance = Vector3.SqrMagnitude(ProximityTarget.position - obj.transform.position);
        if (!obj.gameObject.activeInHierarchy && obj.DisabledByProximity && distance < obj.NearDistanceSqr)
        {
            if (currentSet != null && currentSet != m_FrequentlyManagedObjects)
            {
                currentSet.Remove(obj);
                m_FrequentlyManagedObjects.Add(obj);
            }
            obj.Enable();
        }
        else if (obj.gameObject.activeInHierarchy && distance > obj.FarDistanceSqr)
        {
            if (currentSet != null && currentSet != m_InfrequentManagedObjects)
            {
                currentSet.Remove(obj);
                m_InfrequentManagedObjects.Add(obj);
            }
            obj.Disable();
        }
        else
        {
            if (currentSet != null && currentSet != m_MidFrequencyManagedObjects)
            {
                currentSet.Remove(obj);
                m_MidFrequencyManagedObjects.Add(obj);
            }
        }
    }
}
