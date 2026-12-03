using System;
using UnityEngine;

public class CubeRotater : MonoBehaviour
{
    private float _speed = 50f;
    private float _delta = 0f; 
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _delta = GetEntityId();
    }

    // Update is called once per frame
    void Update()
    {
        // transform.rotation = Quaternion.AngleAxis(_delta + _speed * Time.time, Vector3.up);
        var pos = transform.position;
        transform.rotation = Quaternion.AngleAxis(_delta + _speed * Time.time, Vector3.up);
            
        transform.position = new Vector3(
            pos.x,
            (float)Math.Sin(pos.x * 1.2 + pos.z * 3 + Time.timeAsDouble / 1.3f),
            pos.z);
    }
}
