using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    /// <summary>A closed breaker swept from a long back, hollow face and thin returning lip.</summary>
    public static class StormWaveMesh
    {
        public const int LengthSegments = 48, ProfileSteps = 12, RingSize = 96, SprayCount = 56;
        public static Mesh Create(string name, float length, float height, float curl, float thickness, float bottom = 0f)
        {
            bool wall = bottom > 0f;
            // The thickness argument is the judged lip width for the wall, full depth otherwise.
            // Both use the same eight arcs. Only the wall's returning lip enters its duck slab.
            float lipZ = wall ? -thickness * .5f : -height * .35f;
            float depth = wall ? height * 2.6f : thickness;
            float lipY = wall ? bottom : height * .52f;
            float innerZ = wall ? thickness * .5f : lipZ + height * .2f;
            float reach = height * Mathf.Lerp(.28f, .37f, curl);
            Vector2[] points = new[]
            {
                P(lipZ+depth,-1.1f), P(lipZ+depth*.94f,0), P(lipZ+height*1.55f,height*.80f), P(lipZ+height*.825f,height*.93f),
                P(lipZ+height*.66f,height*.99f), P(lipZ+height*.5f,height), P(lipZ+height*.45f,height),
                P(lipZ,height), P(lipZ,height*.85f), P(lipZ,height*.65f),
                P(lipZ,height*.46f), P(innerZ,lipY+height*.02f), P(innerZ,lipY),
                P(innerZ+height*.009f,lipY+height*.025f), P(lipZ+reach,height*1.12f), P(lipZ+reach,height*.90f),
                P(lipZ+height*.52f,height*.66f), P(lipZ+height*.37f,height*.10f), P(lipZ+height*.23f,-1.1f),
                P(lipZ+height*.6f,-1.35f), P(lipZ+depth*.5f,-1.35f), P(lipZ+depth*.7f,-1.3f),
                P(lipZ+depth*.8f,-1.3f), P(lipZ+depth*.96f,-1.2f), P(lipZ+depth,-1.1f)
            };
            var profile = new Vector2[RingSize];
            for (int j=0;j<RingSize;j++)
            {
                int arc=j/ProfileSteps;
                float t=(j%ProfileSteps)/(float)ProfileSteps, s=1-t;
                int k=arc*3;
                profile[j]=s*s*s*points[k]+3*s*s*t*points[k+1]+3*s*t*t*points[k+2]+t*t*t*points[k+3];
            }
            int surfaceCount=(LengthSegments+1)*RingSize;
            var vertices=new Vector3[surfaceCount+2+SprayCount*6];
            var uv=new Vector2[vertices.Length];
            var colors=new Color[vertices.Length];
            for(int i=0;i<=LengthSegments;i++)
            {
                float u=i/(float)LengthSegments, edge=Mathf.Abs(u-.5f)*2;
                // Each outer quarter eases down into the sea; the ridge has three broad peaks.
                float end=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,1,edge));
                float ridge=1-.10f*Mathf.Pow(Mathf.Sin(u*Mathf.PI*4),2)-.045f*Mathf.Pow(Mathf.Sin(u*Mathf.PI*2),2);
                float submerged=wall?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,1,edge)):end;
                for(int j=0;j<RingSize;j++)
                {
                    int k=i*RingSize+j;
                    float y=profile[j].y;
                    float z=profile[j].x;
                    float pin=wall?bottom:0;
                    if(y>pin) y=pin+(y-pin)*ridge*(1-end);
                    if(wall) y+=.10f*Mathf.Pow(Mathf.Sin(u*Mathf.PI*4),2)*(1-end)*Mathf.Exp(-Mathf.Pow((profile[j].y-lipY)/(height*.2f),2));
                    // Crown travel varies along the ridge. Slab boundaries remain exactly +/- .4.
                    z+=height*.06f*Mathf.Sin(u*Mathf.PI*4)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(innerZ,innerZ+height*.4f,z))*Mathf.Clamp01(y/height);
                    // A monotone depth deformation moves both sides of the thin tip together.
                    // It varies the throw without folding the return through the outer surface.
                    z+=height*.05f*Mathf.Pow(Mathf.Sin(u*Mathf.PI*4),2)*Mathf.Clamp01((innerZ-profile[j].x)/(innerZ-lipZ));
                    float attachment=wall && edge<=.75f ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(innerZ,innerZ+height*.3f,profile[j].x)):1;
                    // All submerged body vertices follow fully. Only the above-water judged lip is pinned.
                    if(wall && profile[j].x>innerZ+.0001f)
                        attachment=Mathf.Max(attachment,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,height*.45f,profile[j].y)));
                    y=Mathf.Lerp(y,-1.25f+(profile[j].y+1.1f)*.015f,submerged);
                    if(wall && edge>.75f) z=Mathf.Lerp(z,innerZ+.1f+depth*.25f,submerged*.98f);
                    else if(!wall) z=Mathf.Lerp(z,depth*.3f,end*.97f);
                    vertices[k]=new Vector3((u-.5f)*length,y,z);
                    uv[k]=new Vector2(u,j/(float)RingSize);
                    float lip=Mathf.Exp(-Mathf.Pow((j-48)/1.8f,2))+.8f*Mathf.Exp(-Mathf.Pow((j-24)/3f,2))+.75f*Mathf.Exp(-Mathf.Pow((j-35)/3.5f,2));
                    float thin=Mathf.SmoothStep(0,1,Mathf.InverseLerp(27,38,j))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(49,59,j)));
                    float motion=Mathf.SmoothStep(0,1,Mathf.InverseLerp(pin+.15f,height,y));
                    colors[k]=new Color(attachment,Mathf.Clamp01(lip)*(1-end),motion,thin*(1-end));
                }
            }
            // End caps lie entirely below sea level, with shared boundary vertices.
            for(int side=0;side<2;side++)
            {
                Vector3 centre=Vector3.zero;
                for(int j=0;j<RingSize;j++) centre+=vertices[side*LengthSegments*RingSize+j];
                vertices[surfaceCount+side]=centre/RingSize;
                colors[surfaceCount+side]=new Color(1,0,0,0);
                uv[surfaceCount+side]=new Vector2(side,1);
            }
            // Small elongated spray beads lifted from the curling edge; all use the same material.
            for(int n=0;n<SprayCount;n++)
            {
                int ring=8+n*32/(SprayCount-1), source=ring*RingSize+(n%3==0?25:47);
                Vector3 p=vertices[source]+new Vector3(length*.008f*Mathf.Sin(n*7.31f), height*(.012f+.035f*Mathf.Abs(Mathf.Sin(n*13.7f))), -.015f);
                float r=height*(.002f+.006f*Mathf.Abs(Mathf.Sin(n*3.7f)));
                p.y=Mathf.Min(p.y,height-r*3-.005f);
                p.z=Mathf.Max(p.z,lipZ+r+.001f);
                Vector3[] offsets={Vector3.up*r*3,Vector3.down*r*2,Vector3.left*r,Vector3.right*r,Vector3.forward*r,Vector3.back*r};
                for(int j=0;j<6;j++)
                {
                    int k=surfaceCount+2+n*6+j;
                    vertices[k]=p+offsets[j]; colors[k]=new Color(colors[source].r,1,1,1); uv[k]=new Vector2(uv[source].x,-1);
                }
            }
            var triangles=new int[(LengthSegments*RingSize*2+RingSize*2+SprayCount*8)*3];
            int cursor=0;
            for(int i=0;i<LengthSegments;i++)
                for(int j=0;j<RingSize;j++)
                {
                    int a=i*RingSize+j,b=i*RingSize+(j+1)%RingSize;
                    Add(a,a+RingSize,b); Add(b,a+RingSize,b+RingSize);
                }
            for(int j=0;j<RingSize;j++)
            {
                Add(surfaceCount,j,(j+1)%RingSize);
                Add(surfaceCount+1,LengthSegments*RingSize+(j+1)%RingSize,LengthSegments*RingSize+j);
            }
            for(int n=0;n<SprayCount;n++)
            {
                int k=surfaceCount+2+n*6;
                Add(k,k+2,k+4);Add(k,k+4,k+3);Add(k,k+3,k+5);Add(k,k+5,k+2);
                Add(k+1,k+4,k+2);Add(k+1,k+3,k+4);Add(k+1,k+5,k+3);Add(k+1,k+2,k+5);
            }
            var mesh=new Mesh {name=name,vertices=vertices,uv=uv,colors=colors,triangles=triangles};
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
            void Add(int a,int b,int c) {triangles[cursor++]=a;triangles[cursor++]=b;triangles[cursor++]=c;}
        }
        private static Vector2 P(float z,float y)=>new Vector2(z,y);
    }
}
