using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

// Safety net: put on the XR Origin. If the player drops below Fall Height, the screen fades
// and they are put back: inside an assembly room -> that room's spawn, otherwise -> Respawn Point
// (or where they started the game).
public class FallRespawn : MonoBehaviour
{
    public float fallHeight = -5f;
    public Transform respawnPoint;            // optional, e.g. the Wing A entrance
    public float fadeTime = 0.3f;

    XROrigin origin;
    CharacterController cc;
    Vector3 startPos;
    Quaternion startRot;
    bool busy;

    void Awake()
    {
        origin = GetComponent<XROrigin>();
        cc = GetComponent<CharacterController>();
        startPos = transform.position;
        startRot = transform.rotation;
    }

    void Update()
    {
        if (!busy && transform.position.y < fallHeight) StartCoroutine(Respawn());
    }

    IEnumerator Respawn()
    {
        busy = true;
        yield return ScreenFader.FadeOut(fadeTime);

        Vector3 pos; Vector3 facing;
        if (HeadsetPortal.Active && HeadsetPortal.Active.roomSpawn)
        { pos = HeadsetPortal.Active.roomSpawn.position; facing = HeadsetPortal.Active.roomSpawn.forward; }
        else if (respawnPoint)
        { pos = respawnPoint.position; facing = respawnPoint.forward; }
        else
        { pos = startPos; facing = startRot * Vector3.forward; }

        if (cc) cc.enabled = false;
        transform.position = pos;
        if (origin)
        {
            var cam = origin.Camera.transform;
            float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.forward, Vector3.up), Vector3.ProjectOnPlane(facing, Vector3.up), Vector3.up);
            origin.RotateAroundCameraUsingOriginUp(angle);
            var c = cam.position; var o = transform.position;
            transform.position += new Vector3(pos.x - c.x, 0, pos.z - c.z);   // stand exactly on the spot
        }
        if (cc) cc.enabled = true;

        yield return ScreenFader.FadeIn(fadeTime);
        busy = false;
    }
}
