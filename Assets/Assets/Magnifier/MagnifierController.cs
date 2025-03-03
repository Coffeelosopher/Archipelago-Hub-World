using UnityEngine;

public class magnifierController: MonoBehaviour
{
    public Transform activeWeapon;

    public Transform defaultPosition;
    public Transform usePosition;
    public Vector3 magnifierPosition; // set to 0 0 0 in inspector

    public float aimSpeed = 0.25f; // time to enter ADS
    //public float defaultFOV = 80f; // FOV in degrees
    //public float zoomRatio = 0.5f; // 1/zoom times

    public Camera astroCamFirst; // first person Astronaut camera

    void Update()
    {
        // use Magnifier camera and gun movement
        if(Input.GetButton("inspect"))
        //if (Input.GetKey(KeyCode.L))
        {
            magnifierPosition = Vector3.Lerp(magnifierPosition, usePosition.localPosition, aimSpeed * Time.deltaTime);
            activeWeapon.localPosition = magnifierPosition;
            //SetFieldOfView(Mathf.Lerp(astroCamFirst.fieldOfView, zoomRatio * defaultFOV, aimSpeed * Time.deltaTime));
        }
        else
        {
            magnifierPosition = Vector3.Lerp(magnifierPosition, defaultPosition.localPosition, aimSpeed * Time.deltaTime);
            activeWeapon.localPosition = magnifierPosition;
            //SetFieldOfView(Mathf.Lerp(astroCamFirst.fieldOfView, defaultFOV, aimSpeed * Time.deltaTime));
        }
    }
    
    //void SetFieldOfView(float fov) 
    //{
    //    astroCamFirst.fieldOfView = fov;
    //}
}