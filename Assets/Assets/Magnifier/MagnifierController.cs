using Unity.VisualScripting;
using UnityEngine;

public class MagnifierController: MonoBehaviour
{
    public Transform activeWeapon;

    public Transform defaultPosition;
    public Transform usePosition;
    public Vector3 magnifierPosition; // set to 0 0 0 in inspector
    internal bool lockMagnifierON = false;
    internal bool magnifierON = false;

    public float aimSpeed = 0.25f; // time to enter ADS
    //public float defaultFOV = 80f; // FOV in degrees
    //public float zoomRatio = 0.5f; // 1/zoom times

    public Camera astroCamFirst; // first person Astronaut camera

    void Update()
    {
        magnifierON = Input.GetButton("inspect");
        
        useMagnifier(magnifierON || lockMagnifierON); //Animation
        
        //SetFieldOfView(Mathf.Lerp(astroCamFirst.fieldOfView, zoomRatio * defaultFOV, aimSpeed * Time.deltaTime));
        //SetFieldOfView(Mathf.Lerp(astroCamFirst.fieldOfView, defaultFOV, aimSpeed * Time.deltaTime));
        activeWeapon.localPosition = magnifierPosition;
    }
    
    
    public void useMagnifier(bool use)
    {
        magnifierPosition = Vector3.Lerp(magnifierPosition, use ? usePosition.localPosition : defaultPosition.localPosition, aimSpeed * Time.deltaTime);
        activeWeapon.localPosition = magnifierPosition;
    }
    
    //void SetFieldOfView(float fov) 
    //{
    //    astroCamFirst.fieldOfView = fov;
    //}
}