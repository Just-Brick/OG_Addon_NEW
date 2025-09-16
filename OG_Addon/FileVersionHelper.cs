using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

public static class FileVersionHelper
{
    //public static bool CompareFileToCheckSum(string filename, string checkSum)
    //{
    //	if (!File.Exists(filename))
    //	{
    //		return false;
    //	}
    //	return Md5SumFile(filename) == checkSum;
    //}

    public static string Md5SumFile(string filename)
    {
        byte[] inputBytes = File.ReadAllBytes(filename);
        return Md5Sum(inputBytes);
    }

    public static string Md5SumString(string input)
    {
        ASCIIEncoding aSCIIEncoding = new ASCIIEncoding();
        byte[] bytes = aSCIIEncoding.GetBytes(input);
        return Md5Sum(bytes);
    }

    public static string Md5Sum(byte[] inputBytes)
    {
        MD5CryptoServiceProvider mD5CryptoServiceProvider = new MD5CryptoServiceProvider();
        byte[] array = mD5CryptoServiceProvider.ComputeHash(inputBytes);
        string text = string.Empty;
        for (int i = 0; i < array.Length; i++)
        {
            text += Convert.ToString(array[i], 16).PadLeft(2, '0');
        }
        return text.PadLeft(32, '0');
    }
}
