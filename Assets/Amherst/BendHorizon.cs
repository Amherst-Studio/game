using UnityEngine;
using UnityEngine.Rendering;
using System;
namespace Amherst {
    public sealed partial class Neighborhood {
        // One material per 4,-8 triangle, reusing the actual valley vertices.
        // Never retain a pooled active page. No overlay or depth offset.
        Material bendSlope;
        MeshRenderer ridgeRenderer;
        bool ridgePatch;
        Material[] plainRidge36,patchRidge36;
        const MeshUpdateFlags BendUpload=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
        const int BendWidth=24;
        readonly int[] bendBlank=new int[BendWidth*6],bendElements=new int[BendWidth*BendWidth*6];
        readonly int[] bendUndo=new int[BendWidth];
        int bendRows,bendStride;
        int[] ridgeRow;
        void CreateBendRidge(){
            var image=Resources.Load<Texture2D>("BendPage");
            if(!image||image.width!=1024||image.height!=1024||image.mipmapCount!=11)
                throw new System.IO.InvalidDataException("Missing Cherry Lane surface page");
            image.filterMode=FilterMode.Trilinear;
            image.wrapMode=TextureWrapMode.Clamp;
            image.anisoLevel=4;
            bendSlope=Lit(image,.08f);
            bendSlope.SetTextureScale("_BaseMap",new Vector2(64,64));
            bendSlope.SetTextureOffset("_BaseMap",new Vector2(-32.5f,-23.25f));
            ridge.SetIndexBufferParams(ridgeOrder.Length+bendElements.Length,IndexFormat.UInt32);
            ridge.SetIndexBufferData(ridgeOrder,0,0,ridgeOrder.Length,BendUpload);
            PublishBendBounds(new Bounds(),0);
            ridgeRenderer=Make(transform,"Pioneer Valley ridgelines",ridge,slope).GetComponent<MeshRenderer>().Unbounced();
            plainRidge36=new[]{slope,slope};
            patchRidge36=new[]{slope,bendSlope};
            ridgeRenderer.sharedMaterials=plainRidge36;
            ridgeRenderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        readonly SubMeshDescriptor[] bendRanges36=new SubMeshDescriptor[2];
        void PublishBendBounds(Bounds bounds,int count){
            // Surface Cache tracks a fixed number of material slots per renderer. When the
            // patch is absent, the second slot draws the last row of the ordinary grid.
            bool patch=count>0;
            int split=patch?ridgeOrder.Length:ridgeRow[steps.Length-2];
            int tail=patch?count:ridgeOrder.Length-split;
            // Growing the first range would overlap the old last row until the second moves.
            bendRanges36[0]=new SubMeshDescriptor(0,split){bounds=bounds,firstVertex=0,vertexCount=samples.Length};
            bendRanges36[1]=new SubMeshDescriptor(split,tail){bounds=bounds,firstVertex=0,vertexCount=samples.Length};
            ridge.SetSubMeshes(bendRanges36,0,2,BendUpload);
            if(ridgePatch!=patch){
                ridgePatch=patch;
                ridgeRenderer.sharedMaterials=patch?patchRidge36:plainRidge36;
            }
        }
        void PublishBendRidge(Vector2Int cell,Bounds bounds){
            // Restore only the previously published rows. A discarded async
            // rebuild has never owned any of these GPU slots.
            for(int n=0;n<bendRows;n++)ridge.SetIndexBufferData(ridgeOrder,bendUndo[n],bendUndo[n],bendStride,BendUpload);
            bendRows=0;
            int d=Distance(cell,new Vector2Int(4,-8));
            if(d<3||d>15){PublishBendBounds(bounds,0);return;}
            int x=144*(4-cell.x)-72,z=144*(-8-cell.y)-72;
            int i=Array.BinarySearch(steps,x),j=Array.BinarySearch(steps,z);
            int right=Array.BinarySearch(steps,x+144),bottom=Array.BinarySearch(steps,z+144);
            if(i<0||j<0||right<=i||bottom<=j||right-i>BendWidth||bottom-j>BendWidth)
                throw new System.IO.InvalidDataException("Bend grid coverage");
            int hidden=Array.BinarySearch(steps,348)-Array.BinarySearch(steps,-348);
            bendStride=6*(right-i);
            for(int r=j;r<bottom;r++){
                int skip=steps[r]>=-348&&steps[r]<348&&x>=348?hidden:0;
                int start=ridgeRow[r]+(i-skip)*6;
                if(ridgeOrder[start]!=r*steps.Length+i||ridgeOrder[start+bendStride-1]!=(r+1)*steps.Length+right)
                    throw new System.IO.InvalidDataException("Bend grid span");
                Array.Copy(ridgeOrder,start,bendElements,bendRows*bendStride,bendStride);
                ridge.SetIndexBufferData(bendBlank,0,start,bendStride,BendUpload);
                bendUndo[bendRows++]=start;
            }
            ridge.SetIndexBufferData(bendElements,0,ridgeOrder.Length,bendRows*bendStride,BendUpload);
            PublishBendBounds(bounds,bendRows*bendStride);
        }
    }
}
