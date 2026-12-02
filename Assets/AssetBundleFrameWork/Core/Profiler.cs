using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace AssetBundleFrameWork.Core
{
    //性能分析工具
    public class Profiler
    {
        //测量函数耗时的方法
        private static readonly Stopwatch ms_Stopwatch =Stopwatch.StartNew();
        private static readonly StringBuilder ms_StringBuilder = new StringBuilder();
        private static readonly List<Profiler> ms_Stack =new List<Profiler>();
        
        
        
        private List<Profiler> m_children;
        private string m_Name;
        private int m_Level;
        private long m_Timestamp;
        private long m_Time;
        private int m_Count;
        
        public Profiler(string name)
        {
            m_children = null;
            m_Name = name;
            m_Level = 0;
            m_Timestamp = 0;
            m_Time = 0;
            m_Count = 0;
        }
        //不是继承，而是调用同一个类里的另一个只接受name的构造函数
        private Profiler(string name, int level) : this(name)
        {
            m_Level=level;
        }
        
        //创建子流程
        public Profiler CreateChild(string name)
        {
            if (m_children == null)
            {
                m_children = new List<Profiler>();
            }
            
            Profiler profiler =new Profiler(name,m_Level+1);
            m_children.Add(profiler);
            return profiler;
        }

        public void Start()
        {
            //时间戳不对抛出异常
            if (m_Timestamp != -1)
            {
                throw new Exception(
                    $"{nameof(Profiler)} {nameof(Start)}error,repeat start,name:{m_Name})");
            }
             //开始计时
            m_Timestamp = ms_Stopwatch.ElapsedTicks;
        }
        
        public void Stop()
        {
            //时间戳不对抛出异常
            if (m_Timestamp != -1)
            {
                throw new Exception(
                    $"{nameof(Profiler)} {nameof(Start)}error,repeat stop,name:{m_Name})");
            }
             //计算耗时的时间
            m_Time = ms_Stopwatch.ElapsedTicks -m_Timestamp;
            
            m_Count+=1;
            m_Timestamp = -1;
        }
        
        //输出
        public void Format()
        {
             ms_StringBuilder.AppendLine();

             for (int i = 0; i < m_Level; ++i)
             {
                 ms_StringBuilder.Append(i < m_Level -1?"|":"|--");
             }
             
             ms_StringBuilder.Append(m_Name);

             if (m_Count <= 0)
             {
                 return;
             }
             ms_StringBuilder.Append("[");
             ms_StringBuilder.Append("Count");
             ms_StringBuilder.Append(":");
             ms_StringBuilder.Append(m_Count);
             ms_StringBuilder.Append(",");
             ms_StringBuilder.Append("Time");
             ms_StringBuilder.Append(":");
            //打印时间
             ms_StringBuilder.Append($"{(float)m_Time/TimeSpan.TicksPerMillisecond:F2}");
             ms_StringBuilder.Append("毫秒");
             
             ms_StringBuilder.Append($"{(float)m_Time/TimeSpan.TicksPerSecond:F2}");
             ms_StringBuilder.Append("秒");
             
             ms_StringBuilder.Append($"{(float)m_Time/TimeSpan.TicksPerMinute:F2}");
             ms_StringBuilder.Append("分");
        }

        public override string ToString()
        {
            ms_StringBuilder.Clear();
            ms_Stack.Clear();
            ms_Stack.Add(this);

            while (ms_Stack.Count > 0)
            {
                int index= ms_Stack.Count - 1;
                Profiler profiler = ms_Stack[index];
                ms_Stack.RemoveAt(index);//删除
                profiler.Format();
                
                List<Profiler> children = profiler.m_children;
                if (children == null)
                {
                    continue;
                }

                for (int i =children.Count -1;i>=0;--i)
                {
                    ms_Stack.Add(children[i]);
                }
                 
            }
            return ms_StringBuilder.ToString();
        }
        
    }
}