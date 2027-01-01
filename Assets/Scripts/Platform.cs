using UnityEngine;

public class Platform : MonoBehaviour
{

    [Header("Platform attributes")]
    [SerializeField] int platformHeight;

    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        //if(collision.CompareTag(""))
    }

    public int GetPlatformHeight()
    {
        return platformHeight;
    }
}
