// using System.Diagnostics;
using UnityEngine;
using FMODUnity;

public class FMODEvents : MonoBehaviour
{
  
    [field: Header("Music/Ambiance")]
    [field: SerializeField] public EventReference homeAmbiance {get; private set;}
    [field: SerializeField] public EventReference raceMusic {get; private set;}
    

    // [field: Header("UI")]
    // [field: SerializeField] public EventReference navigateSound {get; private set;}
    // [field: SerializeField] public EventReference selectSound {get; private set;}

    [field: Header("Target")]
    // [field: SerializeField] public EventReference targetSound {get; private set;}
    [field: SerializeField] public EventReference targetCollectedSound {get; private set;}

    [field: Header("Fighter")]
    [field: SerializeField] public EventReference fighterSound {get; private set;}

    [field: SerializeField] public EventReference laserBulletSound {get; private set;}
    [field: SerializeField] public EventReference impactSound {get; private set;}
    [field: SerializeField] public EventReference wreckSound {get; private set;}
    [field: SerializeField] public static string FIGHTER_PARAM_RPM = "RPM";


    public static FMODEvents instance {get; private set;}
    
    private void Awake()
    {
        if (instance == null) instance = this;
        else Debug.LogError("Existing FMODEvents Reference found in the scene");
    }
    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
