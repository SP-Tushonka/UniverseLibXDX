#if CPP
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using UnityEngine;
using UniverseLib.Config;

#if INTEROP
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#else
using UnhollowerBaseLib;
#endif

namespace UniverseLib.Runtime.Il2Cpp;

internal class Il2CppTextureHelper : TextureHelper
{
#if XDX
    // The raw icalls pass old signatures to Unity 6 functions. BepInXDX's interop calls them correctly.
    private static bool UseManagedApi => true;
#else
    private static bool UseManagedApi => ConfigManager.Bypass_UniverseLib_ICall;
#endif

    internal delegate IntPtr d_EncodeToPNG(IntPtr tex);

    internal delegate void d_Blit2(IntPtr source, IntPtr dest);

    internal delegate IntPtr d_CreateSprite(IntPtr texture, ref Rect rect, ref Vector2 pivot, float pixelsPerUnit,
        uint extrude, int meshType, ref Vector4 border, bool generateFallbackPhysicsShape);

    internal delegate void d_CopyTexture_Region(IntPtr src, int srcElement, int srcMip, int srcX, int srcY,
        int srcWidth, int srcHeight, IntPtr dst, int dstElement, int dstMip, int dstX, int dstY);

#if XDX
    // The Unity 6 references have no constructor that takes a native texture pointer, so it cannot be called here
    protected internal override Texture2D Internal_NewTexture2D(int width, int height)
    {
        return new(width, height, TextureFormat.RGBA32, false);
    }

    protected internal override Texture2D Internal_NewTexture2D(int width, int height, TextureFormat textureFormat, bool mipChain)
    {
        return new(width, height, textureFormat, mipChain);
    }
#else
    [MethodImpl(MethodImplOptions.NoInlining)]
    protected internal override Texture2D Internal_NewTexture2D(int width, int height)
    {
        try
        {
            return new(width, height, TextureFormat.RGBA32, 1, false, IntPtr.Zero);
        }
        catch (MissingMethodException)
        {
            return new(width, height, TextureFormat.RGBA32, false);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    protected internal override Texture2D Internal_NewTexture2D(int width, int height, TextureFormat textureFormat, bool mipChain)
    {
        try
        {
            return new(width, height, textureFormat, mipChain ? -1 : 1, false, IntPtr.Zero);
        }
        catch (MissingMethodException)
        {
            return new(width, height, textureFormat, mipChain);
        }
    }
#endif

    protected internal override void Internal_Blit(Texture tex, RenderTexture rt)
    {
        if (UseManagedApi)
        {
            Graphics.Blit(tex, rt);
        }
        else
        {
            ICallManager.GetICall<d_Blit2>("UnityEngine.Graphics::Blit2")
                .Invoke(tex.ToIl2CppPointer(), rt.ToIl2CppPointer());
        }
    }

    protected internal override byte[] Internal_EncodeToPNG(Texture2D tex)
    {
#if XDX
        return ImageConversion.EncodeToPNG(tex);
#else
        IntPtr arrayPtr = ICallManager.GetICall<d_EncodeToPNG>("UnityEngine.ImageConversion::EncodeToPNG")
            .Invoke(tex.ToIl2CppPointer());

        return arrayPtr == IntPtr.Zero ? null : new Il2CppStructArray<byte>(arrayPtr);
#endif
    }

    protected internal override Sprite Internal_CreateSprite(Texture2D texture)
    {
        var rect = new Rect(0, 0, texture.width, texture.height);
        return
            UseManagedApi ?
            Sprite.Create(texture, rect, Vector2.zero, 100f, 0u, SpriteMeshType.Tight, Vector4.zero) :
            CreateSpriteImpl(texture, rect, Vector2.zero, 100f, 0u, Vector4.zero);
    }

    protected internal override Sprite Internal_CreateSprite(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, Vector4 border)
    {
        return
            UseManagedApi ?
            Sprite.Create(texture, rect, pivot, pixelsPerUnit, extrude, SpriteMeshType.Tight, border) :
            CreateSpriteImpl(texture, rect, pivot, pixelsPerUnit, extrude, border);
    }

    internal static Sprite CreateSpriteImpl(Texture texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, Vector4 border)
    {
        IntPtr spritePtr = ICallManager.GetICall<d_CreateSprite>("UnityEngine.Sprite::CreateSprite_Injected")
            .Invoke(texture.ToIl2CppPointer(), ref rect, ref pivot, pixelsPerUnit, extrude, 1, ref border, false);

        return spritePtr == IntPtr.Zero ? null : new Sprite(spritePtr);
    }

    internal override bool Internal_CanForceReadCubemaps => true;

    internal override Texture Internal_CopyTexture(Texture src, int srcElement, int srcMip, int srcX, int srcY,
        int srcWidth, int srcHeight, Texture dst, int dstElement, int dstMip, int dstX, int dstY)
    {
        if (UseManagedApi)
        {
            Graphics.CopyTexture(
                src, srcElement, srcMip, srcX, srcY, srcWidth, srcHeight,
                dst, dstElement, dstMip, dstX, dstY);
        }
        else
        {
            ICallManager.GetICall<d_CopyTexture_Region>("UnityEngine.Graphics::CopyTexture_Region")
                .Invoke(src.ToIl2CppPointer(), srcElement, srcMip, srcX, srcY, srcWidth, srcHeight, dst.ToIl2CppPointer(), dstElement, dstMip, dstX, dstY);
        }
        return dst;
    }
}
#endif
