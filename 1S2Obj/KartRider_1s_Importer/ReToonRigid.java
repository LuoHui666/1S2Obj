package com.popkart.model.relements;

import java.io.File;
import java.io.IOException;
import java.nio.file.Files;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;

import com.popkart.model.KartObject;
import com.popkart.model.ModelTransform;
import com.popkart.model.Vector3;
import com.popkart.model.network.Packet;

public class ReToonRigid extends Relement {
	
	public Vector3[] vertiex = new Vector3[0];
	private Vector3[] normalVertiex = new Vector3[0];
	private Vector3[] texCoords = new Vector3[0];
	private ReToonRigidMeshFace[] faces = new ReToonRigidMeshFace[0];
	@Override
	public String getClassName() {
		return "ReToonRigid";
	}
	
	@Override
	public void encodeObject(Packet packet, String key, Map<String, Integer> encodeMap) {
		super.encodeObject(packet, key, encodeMap);
		packet.writeInt(0);
		encodeField(packet, this.getClassName() + "_" + this.hashCode(), encodeMap, () -> {
			packet.writeInt(this.vertiex.length);
			for (int i = 0; i < this.vertiex.length; i++) {
				writeVector3(packet, this.vertiex[i]);
			}
			packet.writeInt(this.normalVertiex.length);
			for (int i = 0; i < this.normalVertiex.length; i++) {
				writeVector3(packet, this.normalVertiex[i]);
			}
			packet.writeInt(this.texCoords.length);
			for (int i = 0; i < this.texCoords.length; i++) {
				writeVector3(packet, this.texCoords[i]);
			}
			packet.writeInt(this.faces.length);
			for (int i = 0; i < this.faces.length; i++) {
				if (faces[i].texCoordIndex1 > 32767 || faces[i].texCoordIndex2 > 32767 || faces[i].texCoordIndex3 > 32767) {
					continue;
				}
				if (faces[i].normalVectorIndex1 > 32767 || faces[i].normalVectorIndex2 > 32767 || faces[i].normalVectorIndex3 > 32767) {
					continue;
				}
				if (faces[i].vertexIndex3 > 32767 || faces[i].vertexIndex3 > 32767 || faces[i].vertexIndex3 > 32767) {
					continue;
				}
				//vt vn v
				packet.writeUShort(faces[i].texCoordIndex1);
				packet.writeUShort((faces[i].texCoordIndex2));
				packet.writeUShort((faces[i].texCoordIndex3));
				
				packet.writeUShort(0/*(faces[i].normalVectorIndex1 - 1)*/);
				packet.writeUShort(0/*(faces[i].normalVectorIndex2 - 1)*/);
				packet.writeUShort(0/*(faces[i].normalVectorIndex3 - 1)*/);
				
				packet.writeUShort((faces[i].vertexIndex1));
				packet.writeUShort((faces[i].vertexIndex2));
				packet.writeUShort((faces[i].vertexIndex3));
				packet.writeUShort(faces[i].unknown);
			}
		});
	}
	
	@Override
	public void decodeObject(Packet packet, Map<Integer, KartObject> decodedObjectMap,
			Map<Integer, Object> decodedFieldMap) {
		super.decodeObject(packet, decodedObjectMap, decodedFieldMap);
		packet.skip(4);	//固定00 00 00 00？
		readField(packet, decodedObjectMap, decodedFieldMap, () -> {
			int vertexCount = packet.getInt();
			vertiex = new Vector3[vertexCount];
			for (int i = 0; i < vertexCount; i++) {
				vertiex[i] = readVector3(packet);
			}
			int normalVecCount = packet.getInt();
			normalVertiex = new Vector3[normalVecCount];
			for (int i = 0; i < normalVecCount; i++) {
				normalVertiex[i] = readVector3(packet);
			}
			int texCoordCount = packet.getInt();
			texCoords = new Vector3[texCoordCount];
			for (int i = 0; i < texCoordCount; i++) {
				texCoords[i] = readVector3(packet);
				texCoords[i].z = 1 - texCoords[i].z;
			}
			int meshFaceCount = packet.getInt();
			faces = new ReToonRigidMeshFace[meshFaceCount];
			for (int i = 0; i < meshFaceCount; i++) {
				int vt1 = (int)(packet.getShort());
				int vt2 = (int)(packet.getShort());
				int vt3 = (int)(packet.getShort());
				int vn1 = (int)(packet.getShort());
				int vn2 = (int)(packet.getShort());
				int vn3 = (int)(packet.getShort());
				int v1 = (int)(packet.getShort());
				int v2 = (int)(packet.getShort());
				int v3 = (int)(packet.getShort());
				faces[i] = new ReToonRigidMeshFace(v1,vt1,vn1,v2,vt2,vn2,v3,vt3,vn3, packet.getUShort());
				//System.out.println(String.format("%s %s/%s/%s %s/%s/%s %s/%s/%s", faces[i].unknown, v1,vt1,vn1,v2,vt2,vn2,v3,vt3,vn3));
			}
			return null;
		});
	}
	
	public void importFromObj(String path) throws IOException{
		File file = new File(path);
		if (!file.exists()) {
			return;
		}
		List<String> lines = Files.readAllLines(file.toPath());
		List<String> vertiexList = new ArrayList<>();
		List<String> faceList = new ArrayList<>();
		List<String> normalVertiexList = new ArrayList<>();
		List<String> texCoordList = new ArrayList<>();
		for (String line : lines) {
			if (line.startsWith("v ")) {
				vertiexList.add(line.substring(2).trim());
			} else if(line.startsWith("f ")){
				faceList.add(line.substring(2).trim());
			} else if(line.startsWith("vt ")){
				texCoordList.add(line.substring(3).trim());
			} else if(line.startsWith("vn ")){
				normalVertiexList.add(line.substring(3).trim());
			} else {
				//System.out.println(line);
			}
		}
		vertiex = new Vector3[vertiexList.size()];
		float[][] bounding = new float[][]{
			{9999f,9999f,9999f},
			{-999f,-999f,-999f}
		};
		for (int i = 0; i < vertiex.length; i++) {
			String[] array = vertiexList.get(i).trim().split(" ");
			float[] farray = new float[3];
			for (int j = 0; j < 3; j++) {
				farray[i] = Float.parseFloat(array[j]);
				bounding[0][j] = Math.min(farray[j], bounding[0][j]);
				bounding[1][j] = Math.max(farray[j], bounding[1][j]);
			}
			vertiex[i] = Vector3.create(farray);
		}
		this.bbmin = Vector3.create(bounding[0]);
		this.bbmax = Vector3.create(bounding[1]);
		normalVertiex = new Vector3[normalVertiexList.size()];
		for (int i = 0; i < normalVertiex.length; i++) {
			String[] array = normalVertiexList.get(i).split(" ");
			normalVertiex[i] = new Vector3(0.0f, 0.0f, 0.0f);
			for (int j = 0; j < 3; j++) {
				//Float.parseFloat(array[j]);
			}
		}
		texCoords = new Vector3[texCoordList.size()];
		for (int i = 0; i < texCoords.length; i++) {
			String[] array = texCoordList.get(i).split(" ");
			float[] farray = new float[3];
			for (int j = 0; j < array.length; j++) {
				farray[j] = Float.parseFloat(array[j]);
			}
			texCoords[i] = Vector3.create(farray);
		}
		List<ReToonRigidMeshFace> generateFaceList = new ArrayList<>();
		for (String row : faceList) {
			String[] cols = row.split("[ /]+");
			int v1 = Integer.parseInt(cols[0]) - 1;
			int vt1 = Integer.parseInt(cols[1]) - 1;
			int vn1 = Integer.parseInt(cols[2]) - 1;
			int v2 = Integer.parseInt(cols[3]) - 1;
			int vt2 = Integer.parseInt(cols[4]) - 1;
			int vn2 = Integer.parseInt(cols[5]) - 1;
			int v3 = Integer.parseInt(cols[6]) - 1;
			int vt3 = Integer.parseInt(cols[7]) - 1;
			int vn3 = Integer.parseInt(cols[8]) - 1;
			generateFaceList.add(new ReToonRigidMeshFace(v1, vt1, vn1, v2, vt2, vn2, v3, vt3, vn3, 0));
		}
		faces = generateFaceList.toArray(new ReToonRigidMeshFace[0]);
	}
	
	@Override
	public String exportObj(ModelTransform transform) {
		StringBuilder sb = new StringBuilder();
		for (int i = 0; i < this.vertiex.length; i++) {
			float[] vertex = transform.applyVertex(this.vertiex[i]);
			sb.append("v ");
			sb.append(String.format("%f", vertex[0]));
			sb.append(" ");
			sb.append(String.format("%f", vertex[1]));
			sb.append(" ");
			sb.append(String.format("%f", vertex[2]));
			sb.append("\r\n");
		}
		for (int i = 0; i < this.normalVertiex.length; i++) {
			sb.append("vn ");
			sb.append(String.format("%f", this.normalVertiex[i].x));
			sb.append(" ");
			sb.append(String.format("%f", this.normalVertiex[i].y));
			sb.append(" ");
			sb.append(String.format("%f", this.normalVertiex[i].z));
			sb.append("\r\n");
		}
		for (int i = 0; i < this.texCoords.length; i++) {
			sb.append("vt ");
			sb.append(String.format("%f", this.texCoords[i].y));
			sb.append(" ");
			sb.append(String.format("%f", this.texCoords[i].z));
			sb.append("\r\n");
		}
		
		for (int i = 0; i < faces.length; i++) {
			sb.append("f ");
			sb.append(faces[i].vertexIndex1 + 1);
			sb.append("/");
			sb.append(faces[i].texCoordIndex1 + 1);
			sb.append("/");
			if (faces[i].normalVectorIndex1 > -1) {
				sb.append(faces[i].normalVectorIndex1 + 1);
			}
			
			sb.append(" ");
			sb.append(faces[i].vertexIndex2 + 1);
			sb.append("/");
			sb.append(faces[i].texCoordIndex2 + 1);
			sb.append("/");
			if (faces[i].normalVectorIndex2 > -1) {
				sb.append(faces[i].normalVectorIndex2 + 1);
			}
			
			sb.append(" ");
			sb.append(faces[i].vertexIndex3 + 1);
			sb.append("/");
			sb.append(faces[i].texCoordIndex3 + 1);
			sb.append("/");
			if (faces[i].normalVectorIndex3 > -1) {
				sb.append(faces[i].normalVectorIndex3 + 1);
			}
			sb.append("\r\n");
		}
		return sb.toString();
	}
	
	public static class ReToonRigidMeshFace{
		private int texCoordIndex1;
		private int texCoordIndex2;
		private int texCoordIndex3;
		private int normalVectorIndex1;
		private int normalVectorIndex2;
		private int normalVectorIndex3;
		private int vertexIndex1;
		private int vertexIndex2;
		private int vertexIndex3;
		private int unknown;
		public ReToonRigidMeshFace(int vertexIndex1, int texCoordIndex1,int normalVectorIndex1, 
				int vertexIndex2, int texCoordIndex2,int normalVectorIndex2, 
				int vertexIndex3,  int texCoordIndex3,int normalVectorIndex3,int unknown) {
			super();
			this.texCoordIndex1 = texCoordIndex1;
			this.texCoordIndex2 = texCoordIndex2;
			this.texCoordIndex3 = texCoordIndex3;
			this.normalVectorIndex1 = normalVectorIndex1;
			this.normalVectorIndex2 = normalVectorIndex2;
			this.normalVectorIndex3 = normalVectorIndex3;
			this.vertexIndex1 = vertexIndex1;
			this.vertexIndex2 = vertexIndex2;
			this.vertexIndex3 = vertexIndex3;
			this.unknown = unknown;
		}
		@Override
		public String toString() {
			return "ReToonRigidMeshFace [texCoordIndex1=" + texCoordIndex1 + ", texCoordIndex2=" + texCoordIndex2
					+ ", texCoordIndex3=" + texCoordIndex3 + ", normalVectorIndex1=" + normalVectorIndex1
					+ ", normalVectorIndex2=" + normalVectorIndex2 + ", normalVectorIndex3=" + normalVectorIndex3
					+ ", vertexIndex1=" + vertexIndex1 + ", vertexIndex2=" + vertexIndex2 + ", vertexIndex3="
					+ vertexIndex3 + ", unknown=" + unknown + "]";
		}
	}
}
