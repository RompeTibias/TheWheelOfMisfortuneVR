using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;


[CreateAssetMenu(
    fileName = "SheetImporter",
    menuName = "Editor/SheetImporter",
    order = 1
    
)]

public class SheetImporter : ScriptableObject
{

    [SerializeField] private string objectLink;
    [SerializeField] private string parameterLink;
    [SerializeField] private RarityTable rarityTable;

    private string nameFile = "";
    

    [ContextMenu("Import")]
    public void Test()
    {
        string descarga = Download(objectLink);
        if (descarga == null) return;
        string[] splitArray = descarga.Split(char.Parse("\n"));
        for (int i = 1; i < splitArray.Length; i++)
        {
            string trimName = splitArray[i].Trim();
            if (trimName != null)
            {
                //return;
            }
            
            string[] columArray =  trimName.Split(char.Parse("\t"));

            if (columArray.Length > 5)
            {
                return;
            }
            
            nameFile =  columArray[i];    
        }
        
        
        Debug.Log(Download(parameterLink));
    }
    private string Download(string url, int intentos = 5)
    {
        for (int i = 1; i <= intentos; i++)
        {
            double unityTime = EditorApplication.timeSinceStartup;

            using UnityWebRequest request = UnityWebRequest.Get(url);// using significa que cuando este metodo termine, libera la memoria de esta variable.

            request.SendWebRequest();

            while (request.isDone == false)
            {
                double timePassed = EditorApplication.timeSinceStartup - unityTime;

                if (timePassed > 10)
                {
                    request.Abort();
                    Debug.LogError("La descarga ha tardado demasiado");
                    return null;
                }
            }

            if (request.result == UnityWebRequest.Result.Success)
            {
                return request.downloadHandler.text;
            }

            Debug.LogWarning($"Intento {i}/{intentos} fallido: {request.error}");
        }

        Debug.LogError("No se pudo descargar: " + url);
        return null;
    }

    /*public void FindAllItems()
    {
        dataArray = AssetDatabase.FindAssets("t:ShopItemData");

        if (dataArray.Length >= 1)
        {
            path = AssetDatabase.GUIDToAssetPath(dataArray[0]);

            colorPalette = AssetDatabase.LoadAssetAtPath<ShopItemData>(path);
        }
    }*/
}
