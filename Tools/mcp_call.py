"""Call the local Unity MCP using its official Python MCP client."""
import asyncio
import json
import sys
from mcp import ClientSession
from mcp.client.streamable_http import streamablehttp_client

async def main():
    async with streamablehttp_client('http://127.0.0.1:8087/mcp') as (read, write, _):
        async with ClientSession(read, write) as session:
            await session.initialize()
            if len(sys.argv) > 1 and (sys.argv[1] in ('run_tests', 'get_test_job') or
                    (sys.argv[1] == 'schema' and any(x in sys.argv for x in ('run_tests', 'get_test_job')))):
                await session.call_tool('manage_tools', {'action':'activate', 'group':'testing'})
            if len(sys.argv) == 1:
                result = await session.list_tools()
                print(json.dumps([t.name for t in result.tools]))
                return
            elif sys.argv[1] == 'schema':
                result = await session.list_tools()
                print(json.dumps([{'name':t.name, 'description':t.description, 'inputSchema':t.inputSchema} for t in result.tools if t.name in sys.argv[2:]], indent=2))
                return
            elif sys.argv[1] == 'resources':
                result = await session.list_resources()
            elif sys.argv[1] == 'read':
                result = await session.read_resource(sys.argv[2])
            else:
                args = json.loads(sys.argv[2]) if len(sys.argv) > 2 else {}
                result = await session.call_tool(sys.argv[1], args)
            structured = getattr(result, 'structuredContent', None)
            if structured is not None:
                print(json.dumps(structured, ensure_ascii=False, indent=2))
            else:
                contents = getattr(result, 'contents', None) or getattr(result, 'content', None)
                if contents:
                    for block in contents:
                        value = getattr(block, 'text', None)
                        if value is not None:
                            try: print(json.dumps(json.loads(value), ensure_ascii=False, indent=2))
                            except json.JSONDecodeError: print(value)
                else: print(result.model_dump_json(indent=2))

async def bounded_main():
    await asyncio.wait_for(main(), timeout=65)

asyncio.run(bounded_main())
